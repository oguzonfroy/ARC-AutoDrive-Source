#pragma once

#include "ffb_signal.hpp"

// ARC (2026-11-30): replaces the upstream servo PID. History, both reproduced in sim/servo_test.cpp:
// - upstream: the braking term was capped at half the force cap and the speed was read 40 ms late, so the wheel swung +-165 deg.
// - ARC 1.0.26: straight roads were calm, but a nudge, a hold or a curve still made light direct drive wheels (PXN V10 Pro)
//   swing. A fixed friction push acted as a huge gain around zero speed error, holding the wheel or a curve RAISED the
//   stiffness, and the swing guard was off while the target moved.
// Now the wheel's own response (acceleration per force) is measured and the gain is divided by it, so every wheel gets the
// same, delay tolerant bandwidth. A hand pushing the wheel looks like a stronger wheel and only makes the servo softer.

namespace ets2la_plugin::ffb
{
    constexpr double SERVO_BANDWIDTH      = 6.0;    // rad/s of the speed loop; tolerates ~100 ms of total delay
    constexpr double SERVO_POS_GAIN       = 3.0;    // 1/s: wanted wheel speed per unit of angle error
    constexpr double SERVO_MAX_RATE       = 1.2;    // of lock per second
    constexpr double SERVO_FORCE_CAP      = 4200.0;
    constexpr double SERVO_RESPONSE       = 3.5e-3; // 1/s^2 per force unit, starting guess
    constexpr double SERVO_RESPONSE_MAX   = 0.05;
    constexpr double SERVO_GAIN_MIN       = 80.0;
    constexpr double SERVO_GAIN_MAX       = 5500.0;
    constexpr double SERVO_FORGET_S       = 40.0;
    constexpr double SERVO_TARGET_TAU     = 0.045;
    constexpr double SERVO_FRICTION_SHARE = 0.95; // of the measured friction, only along the target's own motion
    // friction damps the loop: geared wheels take (and need, against stiction) a faster loop, light ones do not
    constexpr double SERVO_GEAR_FROM      = 0.7; // friction as deceleration, 1/s^2
    constexpr double SERVO_GEAR_TO        = 2.0;
    constexpr double SERVO_GEAR_FASTER    = 1.5;
    constexpr double SERVO_FRICTION_MAX   = 2000.0;
    constexpr double SERVO_I_CAP          = 500.0;
    constexpr double SERVO_I_CAP_SMALL    = 1800.0; // small errors are stiction, a driver holding the wheel makes large ones
    constexpr double SERVO_I_SMALL_FROM   = 0.10;
    constexpr double SERVO_I_SMALL_TO     = 0.20;
    constexpr double SERVO_I_BLEED_S      = 0.1;
    constexpr double SERVO_CUT_MIN        = 0.4;
    constexpr double SERVO_CUT_RECOVER    = 0.08;
    constexpr double SERVO_STUCK_BOOST    = 12.0;
    constexpr double SERVO_STUCK_BAND     = 0.02;
    constexpr double SERVO_MOVING_RATE    = 0.05;
    constexpr double SERVO_STILL_RATE     = 0.02;
    constexpr double SERVO_SWING_BAND     = 0.02;
    constexpr double SERVO_SWING_S        = 1.6;
    constexpr int    SERVO_HISTORY        = 64;

    struct ServoLoop
    {
        // what is known about the wheel; survives disengage
        double response  = SERVO_RESPONSE;
        double friction  = 0.0;
        double stiffness = 1.0;

        double target  = 0.0;
        double moving  = 0.0; // smoothed target speed, for the friction push
        double integ   = 0.0;
        double force   = 0.0;
        double clock   = 0.0;
        double flip_at = -10.0;
        double stuck   = 0.0;
        double accel   = 0.0; // of the wheel over the last ~80 ms
        int    side    = 0;
        bool   started = false;

        double past_rate[SERVO_HISTORY]  = {};
        double past_force[SERVO_HISTORY] = {};
        double past_time[SERVO_HISTORY]  = {};
        int    head                      = 0;

        void disengage()
        {
            started = false;
            integ   = 0.0;
            stuck   = 0.0;
            moving  = 0.0;
            accel   = 0.0;
            force   = 0.0;
            side    = 0;
            for (double& t : past_time)
            {
                t = 0.0;
            }
        }

        // Acceleration over the last ~80 ms against the largest force of the last 0.3 s. Rises quickly and fades slowly, so the
        // estimate stays on the soft side.
        void measure(double rate, double dt)
        {
            if (clock - past_time[(head + SERVO_HISTORY - 1) % SERVO_HISTORY] < 0.005)
            {
                return; // keeps 0.3 s of history even at 500 Hz
            }
            past_rate[head]  = rate;
            past_force[head] = std::fabs(force);
            past_time[head]  = clock;
            head             = (head + 1) % SERVO_HISTORY;

            double largest = 0.0, old_rate = rate, old_time = clock;
            for (int k = 0; k < SERVO_HISTORY; k++)
            {
                const double age = clock - past_time[k];
                if (past_time[k] <= 0.0)
                {
                    continue;
                }
                if (age < 0.3 && past_force[k] > largest)
                {
                    largest = past_force[k];
                }
                if (age > 0.06 && age < 0.1 && past_time[k] < old_time)
                {
                    old_rate = past_rate[k];
                    old_time = past_time[k];
                }
            }
            accel = clock - old_time > 0.05 ? (rate - old_rate) / (clock - old_time) : 0.0;
            if (largest > 150.0)
            {
                const double seen = std::fmin(std::fabs(accel) / largest, SERVO_RESPONSE_MAX);
                if (std::fabs(accel) > 0.8 && seen > response)
                {
                    response += (seen - response) * std::fmin(1.0, std::fmax(dt, 0.005) / 0.08);
                }
            }
        }

        // goal/angle: -1..1 of lock, rate: measured wheel speed per second. Returns the wanted DirectInput magnitude.
        double step(double goal, double angle, double rate, double dt)
        {
            dt = ffb_dt_clamp(dt);
            clock += dt;
            if (!started)
            {
                target  = angle; // take over from where the wheel stands
                started = true;
            }
            target += (goal - target) * (1.0 - std::exp(-dt / SERVO_TARGET_TAU));
            const double target_rate = ffb_clamp((goal - target) / SERVO_TARGET_TAU, SERVO_MAX_RATE);
            const double err         = target - angle;
            moving += (target_rate - moving) * (1.0 - std::exp(-dt / 0.15));

            measure(rate, dt);
            if (response > 0.5 * SERVO_RESPONSE)
            {
                response += (0.5 * SERVO_RESPONSE - response) * dt / SERVO_FORGET_S;
            }
            if (std::fabs(rate) > 0.03 && std::fabs(moving) > 0.03 && moving * rate > 0.0) // not while a hand moves the wheel
            {
                const double pushing = ffb_clamp(std::fmax(0.0, (force - accel / response) * (rate > 0.0 ? 1.0 : -1.0)), SERVO_FRICTION_MAX);
                friction += (pushing - friction) * dt / 0.8;
            }

            const int now_side = err > SERVO_SWING_BAND ? 1 : (err < -SERVO_SWING_BAND ? -1 : 0);
            if (now_side != 0 && now_side != side)
            {
                if (side != 0 && clock - flip_at < SERVO_SWING_S)
                {
                    stiffness = std::fmax(SERVO_CUT_MIN, stiffness * 0.75);
                    integ *= 0.3;
                }
                flip_at = clock;
                side    = now_side;
            }
            stiffness = std::fmin(1.0, stiffness + SERVO_CUT_RECOVER * dt);

            const double soft        = std::fmin(1.0, SERVO_RESPONSE / response);
            const double gear        = std::fmax(0.0, std::fmin(1.0, (friction * response - SERVO_GEAR_FROM) / (SERVO_GEAR_TO - SERVO_GEAR_FROM)));
            const double gain        = std::fmax(SERVO_GAIN_MIN, std::fmin(SERVO_GAIN_MAX, SERVO_BANDWIDTH * (1.0 + SERVO_GEAR_FASTER * gear) / response * stiffness));
            const double wanted_rate = ffb_clamp(target_rate + SERVO_POS_GAIN * err, SERVO_MAX_RATE);
            const double pd          = gain * (wanted_rate - rate) + SERVO_FRICTION_SHARE * friction * std::tanh(moving / SERVO_MOVING_RATE);

            // The integral only breaks stiction: it bleeds as soon as the wheel moves, so letting go after a hold does not snap.
            const bool still = std::fabs(rate) < SERVO_STILL_RATE;
            if (integ * err < 0.0)
            {
                integ *= std::exp(-dt / 0.03);
            }
            else if (!still)
            {
                integ *= std::exp(-dt / SERVO_I_BLEED_S);
            }
            stuck = still && std::fabs(err) > SERVO_STUCK_BAND ? stuck + dt : 0.0;
            if (std::fabs(err) > 0.004 && std::fabs(pd + integ) < SERVO_FORCE_CAP)
            {
                const double ki = gain * SERVO_POS_GAIN * (stuck > 0.15 ? SERVO_STUCK_BOOST : 1.0);
                const double small = std::fmax(0.0, std::fmin(1.0, (SERVO_I_SMALL_TO - std::fabs(err)) / (SERVO_I_SMALL_TO - SERVO_I_SMALL_FROM)));
                integ              = ffb_clamp(integ + ki * err * dt, (SERVO_I_CAP + (SERVO_I_CAP_SMALL - SERVO_I_CAP) * small) * soft);
            }
            force = ffb_clamp(pd + integ, SERVO_FORCE_CAP);
            return force;
        }
    };
}
