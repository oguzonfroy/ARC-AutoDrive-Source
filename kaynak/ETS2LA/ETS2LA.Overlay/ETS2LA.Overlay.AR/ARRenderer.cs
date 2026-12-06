using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using ETS2LA.Game.SDK;
using ETS2LA.Game.Telemetry;
using ETS2LA.Logging;
using ETS2LA.Overlay.Shaders;
using Hexa.NET.ImGui;
using Hexa.NET.ImGui.Backends.OpenGL3;
using Hexa.NET.OpenGL;
using TruckLib;

namespace ETS2LA.Overlay.AR;

public class ARRenderer
{
	private CameraData cameraData;

	private GameTelemetryData telemetryData;

	private List<ARRenderCallback> renderCallbacks = new List<ARRenderCallback>();

	private Matrix4x4 thisFrameProjection;

	private Matrix4x4 thisFrameView;

	private Matrix4x4 thisFrameViewProjection;

	private int thisFrameOffsetX;

	private int thisFrameOffsetZ;

	private int thisFrameWidth;

	private int thisFrameHeight;

	private OverlaySettings overlaySettings;

	private GL gl;

	private bool isWindowContextInitialized;

	private ImGuiContextPtr arWindowContext;

	private ARWindowBuffer currentWindowBuffer;

	private ImGuiContextPtr oldContext;

	private LineWithGradient lineWithGradientShader;

	private const float NearClipDistance = 1f;

	public unsafe ARRenderer(GL? gl)
	{
		if (gl == null)
		{
			Logger.Error("ARRenderer: GL context is null, cannot initialize AR renderer.", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\AR\\AR.cs", 45);
			return;
		}
		this.gl = gl;
		lineWithGradientShader = new LineWithGradient(gl);
		ImGuiContextPtr currentContext = ImGui.GetCurrentContext();
		arWindowContext = ImGui.CreateContext(currentContext.IO.Fonts);
		ImGui.SetCurrentContext(arWindowContext);
		ImGuiIOPtr iO = ImGui.GetIO();
		iO.DisplaySize = new Vector2(1280f, 720f);
		iO.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;
		currentWindowBuffer = new ARWindowBuffer(gl, 1280, 720);
		cameraData = CameraProvider.Current.GetCurrentData();
		telemetryData = GameTelemetry.Current.GetCurrentData();
		overlaySettings = OverlaySettingsHandler.Current.GetSettings();
		OverlaySettingsHandler.Current.OnSettingsUpdated += OnOverlaySettingsUpdated;
		ImGui.SetCurrentContext(currentContext);
	}

	private void OnOverlaySettingsUpdated(OverlaySettings newSettings)
	{
		overlaySettings = newSettings;
	}

	public void Render()
	{
		thisFrameProjection = default;
		thisFrameView = default;
		thisFrameViewProjection = default;
		GetViewMatrix();
		thisFrameWidth = (int)OverlayHandler.Current.OverlayWidth;
		thisFrameHeight = (int)OverlayHandler.Current.OverlayHeight;
		ARRenderCallback[] array;
		lock (renderCallbacks)
		{
			array = renderCallbacks.ToArray();
		}
		ARRenderCallback[] array2 = array;
		foreach (ARRenderCallback aRRenderCallback in array2)
		{
			try
			{
				aRRenderCallback.Render3D();
			}
			catch (Exception value)
			{
				Logger.Error($"Exception in AR render callback '{aRRenderCallback.Definition.Name}': {value}", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\AR\\AR.cs", 104);
			}
		}
	}

	public void RenderShaders()
	{
		lineWithGradientShader.RenderPass();
	}

	public void RegisterRenderCallback(ARRenderCallback callback)
	{
		lock (renderCallbacks)
		{
			renderCallbacks.Add(callback);
		}
	}

	public void UnregisterRenderCallback(string name)
	{
		lock (renderCallbacks)
		{
			renderCallbacks.RemoveAll((ARRenderCallback callback) => callback.Definition.Name == name);
		}
	}

	public Matrix4x4 GetViewMatrix()
	{
		if (thisFrameView != default(Matrix4x4))
		{
			return thisFrameView;
		}
		thisFrameOffsetX = 512 * cameraData.cx;
		thisFrameOffsetZ = 512 * cameraData.cy;
		Vector3 position = new Vector3(cameraData.position.X, cameraData.position.Y, cameraData.position.Z);
		Vector3 vector = Quaternion.Conjugate(new Quaternion(cameraData.rotation.X, cameraData.rotation.Y, cameraData.rotation.Z, cameraData.rotation.W)).ToEuler();
		Matrix4x4.Invert(Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(0f - vector.Y + (float)Math.PI, 0f - vector.Z + (float)Math.PI, 0f - vector.X)) * Matrix4x4.CreateTranslation(position), out var result);
		thisFrameView = result;
		return result;
	}

	public Matrix4x4 GetProjectionMatrix()
	{
		if (thisFrameProjection != default(Matrix4x4))
		{
			return thisFrameProjection;
		}
		thisFrameProjection = Matrix4x4.Transpose(cameraData.projection);
		return thisFrameProjection;
	}

	public Vector2? WorldToScreen(Vector3 worldPos, int destinationWidth, int destinationHeight)
	{
		if (thisFrameViewProjection == default(Matrix4x4))
		{
			thisFrameViewProjection = GetViewMatrix() * GetProjectionMatrix();
		}
		Vector4 vector = Vector4.Transform(new Vector4(worldPos, 1f), thisFrameViewProjection);
		if (vector.W <= 1f)
		{
			return null;
		}
		Vector3 vector2 = new Vector3(vector.X, vector.Y, vector.Z) / vector.W;
		float x = (vector2.X + 1f) * 0.5f * (float)destinationWidth;
		float y = (1f - vector2.Y) * 0.5f * (float)destinationHeight;
		return new Vector2(x, y);
	}

	public Vector2? WorldToNDC(Vector3 worldPos)
	{
		if (thisFrameViewProjection == default(Matrix4x4))
		{
			thisFrameViewProjection = GetViewMatrix() * GetProjectionMatrix();
		}
		Vector4 vector = Vector4.Transform(new Vector4(worldPos, 1f), thisFrameViewProjection);
		if (vector.W <= 1f)
		{
			return null;
		}
		return new Vector2(vector.X / vector.W, vector.Y / vector.W);
	}

	public Vector3 ARCoordinateToVector3(ARCoordinate coord)
	{
		switch (coord.Center)
		{
		case ARCoordinateCenter.World:
			return new Vector3(coord.OffsetX - (float)thisFrameOffsetX, coord.OffsetY, coord.OffsetZ - (float)thisFrameOffsetZ);
		case ARCoordinateCenter.Truck:
		{
			Vector3 vector = coord.OffsetToVector3();
			return new Vector3(vector.X + cameraData.truckPosition.X - (float)thisFrameOffsetX, vector.Y + cameraData.truckPosition.Y, vector.Z + cameraData.truckPosition.Z - (float)thisFrameOffsetZ);
		}
		case ARCoordinateCenter.Camera:
			return coord.OffsetToVector3() + cameraData.position;
		default:
			throw new ArgumentException("Invalid ARCoordinateCenter");
		}
	}

	private uint ConvertColor(uint rgba)
	{
		return ((rgba & 0xFF000000u) >> 24) | ((rgba & 0xFF0000) >> 8) | ((rgba & 0xFF00) << 8) | ((rgba & 0xFF) << 24);
	}

	private bool ShouldRenderAR()
	{
		if (!overlaySettings.RenderAR || overlaySettings.DisableOverlay)
		{
			return false;
		}
		return true;
	}

	private bool AllPointsOutsideRenderDistance(params ReadOnlySpan<ARCoordinate> points)
	{
		float maxARDistance = overlaySettings.MaxARDistance;
		Vector3 position = cameraData.position;
		ReadOnlySpan<ARCoordinate> readOnlySpan = points;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			ARCoordinate coord = readOnlySpan[i];
			if (Vector3.Distance(ARCoordinateToVector3(coord), position) <= maxARDistance)
			{
				return false;
			}
		}
		return true;
	}

	public void Draw3DLine(ARCoordinate start, ARCoordinate end, uint color, float thickness = 1f)
	{
		if (!ShouldRenderAR())
		{
			return;
		}
		InlineArray2<ARCoordinate> buffer = default;
		buffer[0] = start;
		buffer[1] = end;
		if (!AllPointsOutsideRenderDistance(buffer))
		{
			Vector2? vector = WorldToScreen(ARCoordinateToVector3(start), thisFrameWidth, thisFrameHeight);
			Vector2? vector2 = WorldToScreen(ARCoordinateToVector3(end), thisFrameWidth, thisFrameHeight);
			if (vector.HasValue && vector2.HasValue)
			{
				ImGui.GetBackgroundDrawList().AddLine(vector.Value, vector2.Value, ConvertColor(color), thickness);
			}
		}
	}

	public void Draw3DLineWithGradient(IReadOnlyList<ARCoordinate> leftPoints, IReadOnlyList<ARCoordinate> rightPoints, uint color, float transparentValue = 0f, uint secondaryColor = 0u, float secondaryColorDist = -1f)
	{
		if (!ShouldRenderAR() || leftPoints == null || rightPoints == null)
		{
			return;
		}
		int num = Math.Min(leftPoints.Count, rightPoints.Count);
		if (num < 2)
		{
			return;
		}
		Vector3 position = cameraData.position;
		float nearFadeStart = 35f;
		float nearFadeEnd = 15f;
		float farFadeStart = 60f;
		float farFadeEnd = 150f;
		float secondaryColorFadeStart = secondaryColorDist - 10f;
		float secondaryColorFadeEnd = secondaryColorDist + 10f;
		Vector4 colVec = new Vector4((float)((color & 0xFF000000u) >> 24) / 255f, (float)((color & 0xFF0000) >> 16) / 255f, (float)((color & 0xFF00) >> 8) / 255f, (float)(color & 0xFF) / 255f);
		Vector4 secondaryColorVec = new Vector4((float)((secondaryColor & 0xFF000000u) >> 24) / 255f, (float)((secondaryColor & 0xFF0000) >> 16) / 255f, (float)((secondaryColor & 0xFF00) >> 8) / 255f, (float)(secondaryColor & 0xFF) / 255f);
		for (int i = 0; i < num - 1; i++)
		{
			ARCoordinate aRCoordinate = leftPoints[i];
			ARCoordinate aRCoordinate2 = rightPoints[i];
			ARCoordinate aRCoordinate3 = leftPoints[i + 1];
			ARCoordinate aRCoordinate4 = rightPoints[i + 1];
			InlineArray4<ARCoordinate> buffer = default;
			buffer[0] = aRCoordinate;
			buffer[1] = aRCoordinate2;
			buffer[2] = aRCoordinate3;
			buffer[3] = aRCoordinate4;
			if (!AllPointsOutsideRenderDistance(buffer))
			{
				Vector2? vector = WorldToNDC(ARCoordinateToVector3(aRCoordinate));
				Vector2? vector2 = WorldToNDC(ARCoordinateToVector3(aRCoordinate2));
				Vector2? vector3 = WorldToNDC(ARCoordinateToVector3(aRCoordinate4));
				Vector2? vector4 = WorldToNDC(ARCoordinateToVector3(aRCoordinate3));
				if (vector.HasValue && vector2.HasValue && vector3.HasValue && vector4.HasValue)
				{
					float num2 = Vector3.Distance(ARCoordinateToVector3(aRCoordinate), position);
					float num3 = Vector3.Distance(ARCoordinateToVector3(aRCoordinate3), position);
					lineWithGradientShader.AddGlowQuad(vector.Value, vector2.Value, vector3.Value, vector4.Value, GetColor(num2), GetColor(num3), GetProgressFloat(num2), GetProgressFloat(num3), transparentValue);
				}
			}
		}
		Vector4 GetColor(float num4)
		{
			if (secondaryColorDist > 0f && num4 >= secondaryColorFadeStart && num4 <= secondaryColorFadeEnd)
			{
				float amount = (num4 - secondaryColorFadeStart) / (secondaryColorFadeEnd - secondaryColorFadeStart);
				return Vector4.Lerp(colVec, secondaryColorVec, amount);
			}
			if (secondaryColorDist > 0f && num4 >= secondaryColorFadeEnd)
			{
				return secondaryColorVec;
			}
			return colVec;
		}
		float GetProgressFloat(float num4)
		{
			if (num4 < nearFadeEnd)
			{
				return 1f;
			}
			if (num4 < nearFadeStart)
			{
				return (num4 - nearFadeStart) / (nearFadeEnd - nearFadeStart);
			}
			if (num4 > farFadeStart)
			{
				return (num4 - farFadeStart) / (farFadeEnd - farFadeStart);
			}
			if (num4 > farFadeEnd)
			{
				return 1f;
			}
			return 0f;
		}
	}

	public void Draw3DCircle(ARCoordinate center, float radius, uint color, bool filled = false, float thickness = 1f)
	{
		if (!ShouldRenderAR() || AllPointsOutsideRenderDistance((ARCoordinate)center))
		{
			return;
		}
		Vector2? vector = WorldToScreen(ARCoordinateToVector3(center), thisFrameWidth, thisFrameHeight);
		if (vector.HasValue)
		{
			if (filled)
			{
				ImGui.GetBackgroundDrawList().AddCircleFilled(vector.Value, radius, ConvertColor(color));
			}
			else
			{
				ImGui.GetBackgroundDrawList().AddCircle(vector.Value, radius, ConvertColor(color), thickness);
			}
		}
	}

	public unsafe void Draw3DPolygon(ARCoordinate[] points, uint color, bool filled = false, float thickness = 1f)
	{
		if (!ShouldRenderAR() || points == null || points.Length < 3 || AllPointsOutsideRenderDistance(points))
		{
			return;
		}
		Vector2[] array = new Vector2[points.Length];
		for (int i = 0; i < points.Length; i++)
		{
			Vector2? vector = WorldToScreen(ARCoordinateToVector3(points[i]), thisFrameWidth, thisFrameHeight);
			if (!vector.HasValue)
			{
				return;
			}
			array[i] = vector.Value;
		}
		if (filled)
		{
			fixed (Vector2* points2 = &array[0])
			{
				ImGui.GetBackgroundDrawList().AddConvexPolyFilled(points2, array.Length, ConvertColor(color));
			}
			return;
		}
		for (int j = 0; j < array.Length; j++)
		{
			ImGui.GetBackgroundDrawList().AddLine(array[j], array[(j + 1) % array.Length], ConvertColor(color), thickness);
		}
	}

	public void Draw3DQuad(ARCoordinate p1, ARCoordinate p2, ARCoordinate p3, ARCoordinate p4, uint color, bool filled = false, float thickness = 1f)
	{
		if (!ShouldRenderAR())
		{
			return;
		}
		InlineArray4<ARCoordinate> buffer = default;
		buffer[0] = p1;
		buffer[1] = p2;
		buffer[2] = p3;
		buffer[3] = p4;
		if (AllPointsOutsideRenderDistance(buffer))
		{
			return;
		}
		Vector2? vector = WorldToScreen(ARCoordinateToVector3(p1), thisFrameWidth, thisFrameHeight);
		Vector2? vector2 = WorldToScreen(ARCoordinateToVector3(p2), thisFrameWidth, thisFrameHeight);
		Vector2? vector3 = WorldToScreen(ARCoordinateToVector3(p3), thisFrameWidth, thisFrameHeight);
		Vector2? vector4 = WorldToScreen(ARCoordinateToVector3(p4), thisFrameWidth, thisFrameHeight);
		if (vector.HasValue && vector2.HasValue && vector3.HasValue && vector4.HasValue)
		{
			if (filled)
			{
				ImGui.GetBackgroundDrawList().AddQuadFilled(vector.Value, vector2.Value, vector3.Value, vector4.Value, ConvertColor(color));
			}
			else
			{
				ImGui.GetBackgroundDrawList().AddQuad(vector.Value, vector2.Value, vector3.Value, vector4.Value, ConvertColor(color), thickness);
			}
		}
	}

	public void Draw3DTriangle(ARCoordinate p1, ARCoordinate p2, ARCoordinate p3, uint color, bool filled = false, float thickness = 1f)
	{
		if (!ShouldRenderAR())
		{
			return;
		}
		InlineArray3<ARCoordinate> buffer = default;
		buffer[0] = p1;
		buffer[1] = p2;
		buffer[2] = p3;
		if (AllPointsOutsideRenderDistance(buffer))
		{
			return;
		}
		Vector2? vector = WorldToScreen(ARCoordinateToVector3(p1), thisFrameWidth, thisFrameHeight);
		Vector2? vector2 = WorldToScreen(ARCoordinateToVector3(p2), thisFrameWidth, thisFrameHeight);
		Vector2? vector3 = WorldToScreen(ARCoordinateToVector3(p3), thisFrameWidth, thisFrameHeight);
		if (vector.HasValue && vector2.HasValue && vector3.HasValue)
		{
			if (filled)
			{
				ImGui.GetBackgroundDrawList().AddTriangleFilled(vector.Value, vector2.Value, vector3.Value, ConvertColor(color));
			}
			else
			{
				ImGui.GetBackgroundDrawList().AddTriangle(vector.Value, vector2.Value, vector3.Value, ConvertColor(color), thickness);
			}
		}
	}

	public void Draw3DText(ARCoordinate position, string text, uint color, float xFactor = 0f, float yFactor = 0f, uint? bgColor = null, uint? bgBorderColor = null, float bgBorderThickness = 1f, float bgPaddingX = 0f, float bgPaddingY = 0f, float bgRounding = 0f)
	{
		if (!ShouldRenderAR() || AllPointsOutsideRenderDistance((ARCoordinate)position))
		{
			return;
		}
		Vector2? vector = WorldToScreen(ARCoordinateToVector3(position), thisFrameWidth, thisFrameHeight);
		if (vector.HasValue)
		{
			Vector2 vector2 = ImGui.CalcTextSize(text);
			Vector2 value = vector.Value;
			value.X -= vector2.X * xFactor;
			value.Y -= vector2.Y * yFactor;
			if (bgColor.HasValue)
			{
				ImGui.GetBackgroundDrawList().AddRectFilled(new Vector2(value.X - bgPaddingX, value.Y - bgPaddingY), new Vector2(value.X + vector2.X + bgPaddingX, value.Y + vector2.Y + bgPaddingY), ConvertColor(bgColor.Value), bgRounding);
			}
			if (bgBorderColor.HasValue)
			{
				ImGui.GetBackgroundDrawList().AddRect(new Vector2(value.X - bgPaddingX, value.Y - bgPaddingY), new Vector2(value.X + vector2.X + bgPaddingX, value.Y + vector2.Y + bgPaddingY), ConvertColor(bgBorderColor.Value), bgRounding, bgBorderThickness);
			}
			ImGui.GetBackgroundDrawList().AddText(value, ConvertColor(color), text);
		}
	}

	public void BeginWindow(string id, ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoBackground, int forceWidth = 0, int forceHeight = 0, float bgOpacity = 1f)
	{
		if (!ShouldRenderAR())
		{
			return;
		}
		if (isWindowContextInitialized)
		{
			Logger.Warn("AR window context already initialized. You probably called BeginWindow without a matching EndWindow.", "C:\\Users\\dev\\arc-harita\\ets2la\\ETS2LA-main\\ETS2LA.Overlay\\AR\\AR.cs", 674);
			return;
		}
		oldContext = ImGui.GetCurrentContext();
		ImGui.SetCurrentContext(arWindowContext);
		ImGuiImplOpenGL3.NewFrame();
		ImGui.NewFrame();
		ImGui.SetNextWindowBgAlpha(bgOpacity);
		ImGui.SetNextWindowPos(new Vector2(0f, 0f));
		if (forceWidth > 0 && forceHeight > 0)
		{
			ImGui.SetNextWindowSize(new Vector2(forceWidth, forceHeight));
		}
		else
		{
			ImGui.SetNextWindowSizeConstraints(new Vector2(0f, 0f), new Vector2(currentWindowBuffer.Width, currentWindowBuffer.Height));
		}
		ImGui.Begin(id, flags);
		isWindowContextInitialized = true;
	}

	public unsafe void EndWindow(ARCoordinate center, Quaternion rotation, float width, bool invertY = false)
	{
		if (!ShouldRenderAR())
		{
			return;
		}
		Vector2 windowSize = ImGui.GetWindowSize();
		Vector2 windowPos = ImGui.GetWindowPos();
		ImGui.End();
		ImGui.Render();
		gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, currentWindowBuffer.Fbo);
		gl.Viewport(0, 0, currentWindowBuffer.Width, currentWindowBuffer.Height);
		gl.ClearColor(0f, 0f, 0f, 0f);
		gl.Clear(GLClearBufferMask.ColorBufferBit);
		ImGuiImplOpenGL3.RenderDrawData(ImGui.GetDrawData());
		gl.BindFramebuffer(GLFramebufferTarget.Framebuffer, 0u);
		ImGui.SetCurrentContext(oldContext);
		if (AllPointsOutsideRenderDistance((ARCoordinate)center))
		{
			isWindowContextInitialized = false;
			return;
		}
		float num = windowSize.Y / windowSize.X;
		float num2 = width * num;
		float num3 = width / 2f;
		float num4 = num2 / 2f;
		Vector3 vector = Quaternion.Conjugate(rotation).ToEuler();
		Quaternion quaternion = Quaternion.CreateFromYawPitchRoll(0f - vector.Y + (float)Math.PI, 0f - vector.Z + (float)Math.PI, 0f - vector.X);
		Vector3 position = new Vector3(0f - num3, num4, 0f);
		Vector3 position2 = new Vector3(num3, num4, 0f);
		Vector3 position3 = new Vector3(num3, 0f - num4, 0f);
		Vector3 position4 = new Vector3(0f - num3, 0f - num4, 0f);
		Matrix4x4 matrix = Matrix4x4.CreateFromQuaternion(quaternion) * Matrix4x4.CreateTranslation(ARCoordinateToVector3(center));
		Vector3 worldPos = Vector3.Transform(position, matrix);
		Vector3 worldPos2 = Vector3.Transform(position2, matrix);
		Vector3 worldPos3 = Vector3.Transform(position3, matrix);
		Vector3 worldPos4 = Vector3.Transform(position4, matrix);
		Vector2? vector2 = WorldToScreen(worldPos, thisFrameWidth, thisFrameHeight);
		Vector2? vector3 = WorldToScreen(worldPos2, thisFrameWidth, thisFrameHeight);
		Vector2? vector4 = WorldToScreen(worldPos3, thisFrameWidth, thisFrameHeight);
		Vector2? vector5 = WorldToScreen(worldPos4, thisFrameWidth, thisFrameHeight);
		if (vector2.HasValue && vector3.HasValue && vector4.HasValue && vector5.HasValue)
		{
			float x = windowPos.X / (float)currentWindowBuffer.Width;
			float y = 1f - (windowPos.Y + windowSize.Y) / (float)currentWindowBuffer.Height;
			float x2 = (windowPos.X + windowSize.X) / (float)currentWindowBuffer.Width;
			float y2 = 1f - windowPos.Y / (float)currentWindowBuffer.Height;
			ImTextureID texId = currentWindowBuffer.Texture;
			ImTextureRef texRef = new ImTextureRef(null, texId);
			ImGui.GetBackgroundDrawList().AddImageQuad(texRef, vector2.Value, vector3.Value, vector4.Value, vector5.Value, invertY ? new Vector2(x, y2) : new Vector2(x, y), invertY ? new Vector2(x2, y2) : new Vector2(x2, y), invertY ? new Vector2(x2, y) : new Vector2(x2, y2), invertY ? new Vector2(x, y) : new Vector2(x, y2), uint.MaxValue);
		}
		isWindowContextInitialized = false;
	}
}
