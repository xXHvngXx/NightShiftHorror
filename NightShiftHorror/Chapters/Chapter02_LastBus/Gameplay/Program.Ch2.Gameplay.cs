using System.Numerics;
using Raylib_cs;

partial class Program
{
	static float ch2Timer = 0f;
	static float ch2RoadScroll = 0f;
	static float ch2BusSpeed = 14.5f;
	static float ch2LookYaw = 0f;
	static float ch2LookPitch = -0.04f;
	static bool ch2TestIllusionActive = false;

	static void StartChapter2FromHome()
	{
		activeChapter = 2;
		ResetChapter2Story();
		ch2Timer = 0f;
		ch2RoadScroll = 0f;
		ch2LookYaw = 0f;
		ch2LookPitch = -0.04f;
		ch2TestIllusionActive = false;
		isPaused = false;
		gameScene = 0;
		Raylib.DisableCursor();
		Raylib.GetMouseDelta();
	}

	static void UpdateAndDrawChapter2(float dt)
	{
		ch2Timer += dt;
		ch2RoadScroll += ch2BusSpeed * dt;

		// ESC để quay lại màn hình Home
		if (Raylib.IsKeyPressed(KeyboardKey.Escape))
		{
			ReturnToHome();
			return;
		}

		// Phím T (Dev Test): Bật/tắt thử hiệu ứng ảo giác kéo dãn hành lang ghế sau
		if (Raylib.IsKeyPressed(KeyboardKey.T))
		{
			ch2TestIllusionActive = !ch2TestIllusionActive;
		}

		float targetIllusion = ch2TestIllusionActive ? 1f : 0f;
		ch2IllusionBlend += (targetIllusion - ch2IllusionBlend) * (1f - MathF.Exp(-3.5f * dt));
		ch2CurrentBusRearZ = Ch2NormalBusRearZ + (Ch2IllusionBusRearZ - Ch2NormalBusRearZ) * ch2IllusionBlend;

		// Giữ chuột phải để ngoái đầu nhìn lại phía sau xe
		ch2IsLookingBack = Raylib.IsMouseButtonDown(MouseButton.Right);
		float baseYaw = ch2IsLookingBack ? MathF.PI : 0f;

		Vector2 md = Raylib.GetMouseDelta();
		ch2LookYaw = Math.Clamp(ch2LookYaw - md.X * 0.0022f, -1.15f, 1.15f);
		ch2LookPitch = Math.Clamp(ch2LookPitch - md.Y * 0.0022f, -0.55f, 0.55f);

		// Rung xóc nhẹ theo mặt đường
		float bumpY = MathF.Sin(ch2Timer * 18f) * 0.008f + MathF.Sin(ch2Timer * 7.5f) * 0.012f;
		float bumpX = MathF.Cos(ch2Timer * 6.2f) * 0.006f;

		Vector3 seatEyePos = new(0.76f + bumpX, 1.24f + bumpY, -3.15f);
		float totalYaw = baseYaw + ch2LookYaw;

		Vector3 forward = new(
			MathF.Sin(totalYaw) * MathF.Cos(ch2LookPitch),
			MathF.Sin(ch2LookPitch),
			MathF.Cos(totalYaw) * MathF.Cos(ch2LookPitch)
		);

		camera.Position = seatEyePos;
		camera.Target = seatEyePos + forward;
		camera.Up = Vector3.UnitY;
		camera.FovY = NormalFov + ch2IllusionBlend * 11f; // Dolly-FOV nhẹ khi khoang xe kéo dãn

		// Vị trí thực thể test ở cuối hành lang ghế
		float testEntityZ = ch2CurrentBusRearZ + 2.2f;

		Raylib.BeginDrawing();
		Raylib.ClearBackground(new Color(6, 8, 12, 255));

		Raylib.BeginMode3D(camera);
		Props.DrawCh2NightEnvironment(ch2RoadScroll, ch2Timer, cityArea: !ch2TestIllusionActive);
		Props.DrawCh2BusInterior(
			rearZ: ch2CurrentBusRearZ,
			lightsOn: true,
			time: ch2Timer,
			entityVisible: ch2TestIllusionActive,
			entityZ: testEntityZ
		);
		Raylib.EndMode3D();

		// Hiệu ứng tối viền màn hình dùng lại từ Core
		DrawVignette(115);

		// HUD hướng dẫn test tạm thời
		string hud = HT(
			"Mouse: Look  |  Hold Right-Click: Look Back  |  [T]: Test Illusion Stretch  |  [ESC]: Home",
			"Chuột: Nhìn quanh  |  Giữ Chuột Phải: Ngoái lại sau  |  [T]: Thử kéo dãn ghế  |  [ESC]: Về Home"
		);
		Raylib.DrawTextEx(viFont, hud, new Vector2(28, ScreenHeight - 42), 20, 1f, new Color(220, 226, 235, 220));

		Raylib.EndDrawing();
	}
}