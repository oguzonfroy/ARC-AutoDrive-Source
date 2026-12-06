// Direksiyon servosu kapali dongu testi (oyunsuz): DLL'deki ServoLoop + ffb_servo_step aynen calisir.
// Gruplar: genis tarama, hafif direct drive (PXN V10 Pro benzeri), disli/kayisli. Duz yol, durtme, tutup birakma (duz+viraj), dalgali viraj, keskin viraj.
#include <algorithm>
#include <cmath>
#include <cstdio>
#include <deque>
#include <functional>
#include <vector>
struct W { double K, fric, meas, act, frame, ffb, nl; };
struct S { double t, h, x, v, u; };
using G = std::function<double(double)>;
// el: t -> {konum, sertlik} ; sertlik>0 iken surucu direksiyonu o konuma ceker
using El = std::function<std::pair<double, double>(double)>;
// nl: oyunun dogrusal olmayan direksiyon ayari; okunan = x*(1-nl)+nl*x*|x|
template <class C> std::vector<S> run(C& c, const W& p, G goal, double T, double x0 = 0, El el = nullptr)
{
    std::vector<S> o;
    std::deque<std::pair<double, double>> xs, us;
    double x = x0, v = 0, h = 0, ua = 0, nm = 0, nf = .004, nh = 0;
    const double d = .0005;
    auto oku = [&](double q) { return q * (1 - p.nl) + p.nl * q * std::fabs(q); };
    for (double t = 0; t < T; t += d)
    {
        xs.push_back({t, x});
        while (xs.size() > 1 && xs[1].first <= t - p.meas) xs.pop_front();
        if (t >= nh) { h = goal(t); nh += 1 / 30.; }
        if (t >= nm) { c.olc(std::round(oku(xs[0].second) * 32767) / 32767, p.frame); nm += p.frame; }
        if (t >= nf) { us.push_back({t + p.act, c.adim(h, p.ffb)}); nf += p.ffb; }
        while (!us.empty() && us.front().first <= t) { ua = us.front().second; us.pop_front(); }
        double f = p.K * ua - .3 * v;
        if (el) { auto e = el(t); if (e.second > 0) f += e.second * (e.first - x) - 2 * std::sqrt(e.second) * v; }
        if (std::fabs(v) < .004 && std::fabs(f) < p.fric) v = 0;
        else { double s = v != 0 ? (v > 0 ? 1 : -1) : (f > 0 ? 1 : -1), n = v + (f - s * p.fric) * d; v = v * n < 0 && std::fabs(f) < p.fric ? 0 : n; }
        x += v * d;
        if (std::fabs(x) > 1) { x = x > 0 ? 1 : -1; v = 0; }
        o.push_back({t, h, oku(x), v, ua});
    }
    return o;
}
struct R { int n = 0, duz = 0, durt = 0, tut = 0, viraj = 0; double hata = 0, kotu = 0, gec = 0, kg = 0, birak = 0, oran = 0, orat = 0, ky = 0, kym = 0; };
// salinim olcusu: son bolumde hata isaret degisimi ve genlik
inline bool salinim(const std::vector<S>& o, double a, double b, double esik)
{
    int f = 0, s = 0;
    for (auto& i : o)
        if (i.t > a && i.t < b) { double e = i.x - i.h; int n = e > esik ? 1 : e < -esik ? -1 : 0; if (n && n != s) { f += s != 0; s = n; } }
    return f >= 3;
}
using L = std::vector<double>;
template <class Y> R tara(const char* ad, Y yap, L Ks, L frs, L ms, double oranSinir)
{
    R r;
    for (double K : Ks) for (double fr : frs) for (double m : ms) for (double f : {1 / 60., 1 / 30.}) for (double nl : {0., .6})
    {
        if (fr / K > oranSinir) continue;
        W p{K, fr, m, .012, f, 1 / 60., nl};
        r.n++;
        auto go = [&](G g, double T, double x0 = 0, El e = nullptr) { auto c = yap(); return run(c, p, g, T, x0, e); };
        bool a = salinim(go([](double) { return .02; }, 8), 4, 8, .02);
        // durtme: 0,3 sn 25 derece cek, birak
        bool b = salinim(go([](double) { return .02; }, 9, 0, [](double t) { return std::pair<double, double>(.08, t > 3 && t < 3.3 ? 400 : 0); }), 4.2, 9, .02);
        // tut-birak: 3 sn 68 derece tut
        auto tb = go([](double) { return .0; }, 12, 0, [](double t) { return std::pair<double, double>(.15, t > 2 && t < 5 ? 400 : 0); });
        bool c = salinim(tb, 6.5, 12, .02);
        auto vt = go([](double t) { return t < 1 ? 0. : .1 * std::min(1., (t - 1) / 4); }, 12, 0, [](double t) { return std::pair<double, double>(0., t > 3 && t < 5.5 ? 400 : 0); });
        c = c || salinim(vt, 7, 12, .02);
        double as = 0; for (auto& i : tb) if (i.t > 5) as = std::max(as, -i.x);
        r.birak = std::max(r.birak, as * 450);
        // virajlar: 70 derece, 1 Hz'in altinda giris-cikis + kucuk LaneAssist dalgasi
        G v = [](double t) { double q = t < 2 ? 0 : .16 * std::sin((t - 2) * .9); return q + .006 * std::sin(t * 7); };
        auto vo = go(v, 14);
        double yx=0,yh=0,px=0,ph=0,vm=0;for(auto&i:vo){if(i.t>4){yx+=std::fabs(i.x-px);yh+=std::fabs(i.h-ph);vm=std::max(vm,std::fabs(i.v));}px=i.x;ph=i.h;} bool e = yx>1.6*yh||vm>1.0; r.oran=std::max(r.oran,yx/yh);r.orat+=yx/yh;
        double hh = 0; int nn = 0; for (auto& i : vo) if (i.t > 4) { hh += (i.x - i.h) * (i.x - i.h); nn++; }
        hh = std::sqrt(hh / nn) * 450; r.hata += hh; r.kotu = std::max(r.kotu, hh);
        auto ko = go([](double t) { return t < 1 ? 0. : std::min(.6, (t - 1) * .5); }, 5);
        double tt = 4; for (auto& i : ko) if (i.x >= .54) { tt = i.t - 2.08; break; }
        r.gec += tt; r.kg = std::max(r.kg, tt);
        auto ky = go([](double t) { return t < 1 ? 0. : .06 * std::sin((t - 1) * 1.2); }, 10); double kh = 0; int kn = 0; for (auto& i : ky) if (i.t > 4) { kh += (i.x - i.h) * (i.x - i.h); kn++; } kh = std::sqrt(kh / kn) * 450; r.ky += kh; r.kym = std::max(r.kym, kh);
        r.duz += a; r.durt += b; r.tut += c; r.viraj += e;
        if ((a || b || c || e)) printf("   K%.1f fr%.1f olc%.0f kare%.0f nl%.1f: %s%s%s%s rms%.0f gec%.2f\n", K * 1e3, fr, m * 1e3, f * 1e3, nl, a ? "duz " : "", b ? "durtme " : "", c ? "tut " : "", e ? "viraj" : "", hh, tt);
    }
    printf("%-26s n=%d salinan: duz %d durtme %d tut-birak %d viraj %d | viraj rms %.1f/%.1f der | sert gec %.2f/%.2f | birakinca asma %.0f | kucuk viraj %.1f/%.1f\n", ad, r.n, r.duz, r.durt, r.tut, r.viraj, r.hata / r.n, r.kotu, r.gec / r.n, r.kg, r.birak, r.ky / r.n, r.kym);
    return r;
}

#include "ffb_servo_loop.hpp"
using namespace ets2la_plugin::ffb;
struct Servo
{
    ServoLoop l; FfbServo s; double st = 0, rate = 0, pv = 0;
    Servo() { ffb_servo_init(&s); }
    void olc(double v, double dt) { rate += ((v - pv) / dt - rate) * (1 - std::exp(-dt / FFB_STEER_RATE_TAU_S)); pv = st = v; }
    double adim(double h, double dt) { return ffb_servo_step(&s, l.step(h, st, rate, dt), 1, st, dt); }
};
int main()
{
    auto y = [] { return Servo(); };
    R g = tara("genis", y, {1.5e-3, 3.5e-3, 7e-3, 12e-3, 20e-3}, {.2, .7, 1.5, 3.}, {.016, .045, .08}, 2000);
    R p = tara("hafif direct drive", y, {2e-3, 3.4e-3, 5e-3, 8e-3, 11e-3}, {.1, .3, .6, 1.}, {.016, .03, .045, .06, .08}, 2000);
    R d = tara("disli", y, {1.5e-3, 2.2e-3, 3e-3, 4e-3}, {.7, 1.2, 2., 2.8}, {.016, .03, .045, .06, .08}, 1300);
    bool gecti = true;
    for (const R* r : {&g, &p, &d})
        gecti = gecti && r->duz + r->durt + r->tut + r->viraj == 0 && r->birak < 100 && r->kg < 0.35;
    puts(gecti ? "GECTI" : "KALDI");
    return !gecti;
}
