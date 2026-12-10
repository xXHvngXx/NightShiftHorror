using System.Numerics;
using Raylib_cs;

partial class Program
{
	static float ch2Timer = 0f;
	static float ch2RoadScroll = 0f;
	static float ch2BusSpeed = 14.5f;
	static float ch2LookYaw = 0f;
	static float ch2LookPitch = -0.04f;

	static string ch2ActiveSpeaker = "";
	static string ch2ActiveLine = "";
	static float ch2SubtitleTimer = 0f;
	static int ch2LastBeatIndex = -1;

	static float ch2FlickerCooldown = 4.5f;
	static float ch2FlickerDuration = 0f;
	static float ch2FinalDepotTimer = 0f;

	static void StartChapter2FromHome()
	{
		activeChapter = 2;
		ResetChapter2Story();
		ch2Timer = 0f;
		ch2RoadScroll = 0f;
		ch2BusSpeed = 14.5f;
		ch2LookYaw = 0f;
		ch2LookPitch = -0.04f;
		ch2ActiveSpeaker = "";
		ch2ActiveLine = "";
		ch2SubtitleTimer = 0f;
		ch2LastBeatIndex = -1;
		ch2FlickerCooldown = 4.5f;
		ch2FlickerDuration = 0f;
		ch2FinalDepotTimer = 0f;
		ch2EndingFade = 0f;
		isPaused = false;
		gameScene = 0;
		Raylib.DisableCursor();
		Raylib.GetMouseDelta();
	}

	static void UpdateAndDrawChapter2(float dt)
	{
		if (ch2Ending != Ch2Ending.None)
		{
			UpdateAndDrawCh2EndingScreen(dt);
			return;
		}

		

		ch2Timer += dt;
		ch2RoadScroll += ch2BusSpeed * dt;

		// Cập nhật lời thoại tự động theo mốc thời gian
		UpdateCh2NarrativeBeats(dt);

		// Chuyển giao các chặng từ 22:45 -> 00:00
		if (ch2CurrentAct == Ch2Act.Boarding && ch2Timer >= 18f)
		{
			ch2CurrentAct = Ch2Act.CitySuburbs;
			ch2StopIndex = 2;
			ch2LinhOnBus = false; // Linh xuống trạm Cầu Bình Triệu
		}
		else if (ch2CurrentAct == Ch2Act.CitySuburbs && ch2Timer >= 31f)
		{
			ch2CurrentAct = Ch2Act.RaincoatGuest;
			ch2StopIndex = 3;
			ch2RaincoatBoarded = true;
			ch2EntityZ = -4.6f; // Ngồi ở băng ghế cuối sau lưng Tú
		}
		else if (ch2CurrentAct == Ch2Act.RaincoatGuest && ch2Timer >= 44.5f)
		{
			ch2CurrentAct = Ch2Act.IllusionShift;
			ch2StopIndex = 5; // Trạm Không Tên // Km 09
			ch2LightsFlickerOff = true;
			ch2FlickerDuration = 0.55f;
		}

		// Xử lý nhìn quanh & giữ chuột phải để ngoái đầu ra sau
		bool wantsLookBack = Raylib.IsMouseButtonDown(MouseButton.Right);
		ch2IsLookingBack = wantsLookBack && !ch2IsExhausted;
		float baseYaw = ch2IsLookingBack ? MathF.PI : 0f;

		Vector2 md = Raylib.GetMouseDelta();
		ch2LookYaw = Math.Clamp(ch2LookYaw - md.X * 0.0022f, -1.15f, 1.15f);
		ch2LookPitch = Math.Clamp(ch2LookPitch - md.Y * 0.0022f, -0.55f, 0.55f);

		// Kích hoạt ảo giác kéo dãn hành lang ghế khi Tú ngoái đầu lại ở mốc 00:00
		if (ch2CurrentAct == Ch2Act.IllusionShift && (ch2IsLookingBack || ch2Timer >= 56f))
		{
			ch2CurrentAct = Ch2Act.SurvivalTiming;
			ch2EntityZ = -31.5f; // Đẩy thực thể ra tít cuối hành lang ghế ảo giác
			ch2BusSpeed = 19.5f; // Bác tài tăng tốc chạy nước rút qua đoạn sương mù
		}

		// Bấm Space để giật chuông xin xuống giữa đường vắng -> Bad Ending 2
		if ((ch2CurrentAct == Ch2Act.RaincoatGuest || ch2CurrentAct == Ch2Act.IllusionShift || ch2CurrentAct == Ch2Act.SurvivalTiming)
			&& Raylib.IsKeyPressed(KeyboardKey.Space))
		{
			ch2Ending = Ch2Ending.PanicJumpOff;
			return;
		}

		// Cập nhật logic sinh tồn Red Light / Green Light + Nhịp thở
		UpdateCh2SurvivalMechanic(dt);

		// Hiệu ứng co dãn chiều sâu khoang xe buýt
		float targetIllusion = ch2CurrentAct == Ch2Act.SurvivalTiming ? 1f : 0f;
		ch2IllusionBlend += (targetIllusion - ch2IllusionBlend) * (1f - MathF.Exp(-3.2f * dt));
		ch2CurrentBusRearZ = Ch2NormalBusRearZ + (Ch2IllusionBusRearZ - Ch2NormalBusRearZ) * ch2IllusionBlend;

		// Rung xóc theo tốc độ xe
		float shakeAmp = ch2CurrentAct == Ch2Act.SurvivalTiming ? 0.015f : 0.008f;
		float bumpY = MathF.Sin(ch2Timer * 18f) * shakeAmp + MathF.Sin(ch2Timer * 7.5f) * (shakeAmp * 1.3f);
		float bumpX = MathF.Cos(ch2Timer * 6.2f) * (shakeAmp * 0.7f);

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
		camera.FovY = NormalFov + ch2IllusionBlend * 11f;

		bool isCity = ch2CurrentAct == Ch2Act.Boarding;

		Raylib.BeginDrawing();
		Raylib.ClearBackground(new Color(5, 7, 11, 255));

		Raylib.BeginMode3D(camera);
		Props.DrawCh2NightEnvironment(ch2RoadScroll, ch2Timer, cityArea: isCity);
		Props.DrawCh2BusInterior(
			rearZ: ch2CurrentBusRearZ,
			lightsOn: !ch2LightsFlickerOff,
			time: ch2Timer,
			linhSeated: ch2LinhOnBus,
			entityVisible: ch2RaincoatBoarded,
			entityZ: ch2EntityZ
		);
		Raylib.EndMode3D();

		// Tối sầm màn hình khi đèn trần nháy tắt
		if (ch2LightsFlickerOff)
		{
			Raylib.DrawRectangle(0, 0, ScreenWidth, ScreenHeight, new Color(0, 0, 0, 215));
		}

		int vignetteAlpha = ch2CurrentAct == Ch2Act.SurvivalTiming
			? (int)(135 + (1f - ch2Breath / Ch2MaxBreath) * 85f)
			: 110;
		DrawVignette(vignetteAlpha);

		DrawCh2Hud();

		Raylib.EndDrawing();
	}

	static void UpdateCh2NarrativeBeats(float dt)
	{
		if (ch2SubtitleTimer > 0f)
		{
			ch2SubtitleTimer -= dt;
		}

		for (int i = ch2LastBeatIndex + 1; i < ch2NarrativeBeats.Length; i++)
		{
			if (ch2Timer >= ch2NarrativeBeats[i].TriggerTime)
			{
				ch2LastBeatIndex = i;
				ch2ActiveSpeaker = HT(ch2NarrativeBeats[i].SpeakerEn, ch2NarrativeBeats[i].SpeakerVi);
				ch2ActiveLine = HT(ch2NarrativeBeats[i].LineEn, ch2NarrativeBeats[i].LineVi);
				ch2SubtitleTimer = 5.2f;

				if (i == 1) ch2StopIndex = 1; // Ngã Tư Hàng Xanh
				if (i == 6) ch2StopIndex = 4; // Đường Ven Kênh - Km 09
			}
		}
	}

	static void UpdateCh2SurvivalMechanic(float dt)
	{
		// Xử lý đèn nhấp nháy
		if (ch2FlickerDuration > 0f)
		{
			ch2FlickerDuration -= dt;
			if (ch2FlickerDuration <= 0f)
			{
				ch2LightsFlickerOff = false;
			}
		}
		else if (ch2CurrentAct == Ch2Act.SurvivalTiming)
		{
			ch2FlickerCooldown -= dt;
			if (ch2FlickerCooldown <= 0f)
			{
				ch2LightsFlickerOff = true;
				ch2FlickerDuration = 0.65f + (float)rng.NextDouble() * 0.65f;
				ch2FlickerCooldown = 4.2f + (float)rng.NextDouble() * 3.0f;
			}
		}

		if (ch2CurrentAct == Ch2Act.SurvivalTiming)
		{
			ch2SurvivalTimer += dt;

			// Thanh nhịp thở / giữ bình tĩnh khi ngoái nhìn
			if (ch2IsLookingBack)
			{
				ch2Breath -= Ch2BreathDrainRate * dt;
				if (ch2Breath <= 0f)
				{
					ch2Breath = 0f;
					ch2IsExhausted = true;
				}
			}
			else
			{
				ch2Breath = MathF.Min(Ch2MaxBreath, ch2Breath + Ch2BreathRecoverRate * dt);
				if (ch2IsExhausted && ch2Breath >= 35f)
				{
					ch2IsExhausted = false;
				}
			}

			// Thực thể chỉ bị ghìm chân khi Tú đang nhìn thẳng lại VÀ đèn đang sáng
			bool entityFrozen = ch2IsLookingBack && !ch2LightsFlickerOff;
			if (!entityFrozen)
			{
				float urgency = 1f + (ch2SurvivalTimer / Ch2SurvivalDuration) * 0.45f;
				ch2EntityZ += 1.55f * urgency * dt;
			}

			// Bị bắt kịp ngay sau lưng ghế (-3.15f)
			if (ch2EntityZ >= -3.65f)
			{
				ch2Ending = Ch2Ending.CaughtInDark;
				return;
			}

			// Sống sót qua hết quãng đường sương mù -> Tới Bến Xe Ngoại Ô
			if (ch2SurvivalTimer >= Ch2SurvivalDuration)
			{
				ch2CurrentAct = Ch2Act.FinalArrival;
				ch2StopIndex = 6;
				ch2RaincoatBoarded = false;
				ch2LightsFlickerOff = false;
				ch2BusSpeed = 5.0f;
				ch2FinalDepotTimer = 0f;
			}
		}
		else if (ch2CurrentAct == Ch2Act.FinalArrival)
		{
			ch2FinalDepotTimer += dt;
			ch2BusSpeed = MathF.Max(0f, ch2BusSpeed - 1.5f * dt);
			if (ch2FinalDepotTimer >= 3.8f)
			{
				ch2Ending = Ch2Ending.SurvivedToDepot;
			}
		}
	}

	static void DrawCh2Hud()
	{
		var stop = ch2Stops[Math.Clamp(ch2StopIndex, 0, ch2Stops.Length - 1)];
		string stopTitle = HT(stop.NameEn, stop.NameVi);

		// Khung bảng LED báo trạm & giờ góc trên bên trái
		Raylib.DrawRectangle(24, 20, 470, 68, new Color(8, 10, 14, 195));
		Raylib.DrawRectangleLines(24, 20, 470, 68, stop.IsGlitched ? new Color(220, 50, 50, 220) : new Color(90, 105, 125, 160));

		Color ledCol = stop.IsGlitched ? new Color(255, 65, 65, 255) : new Color(255, 165, 55, 255);
		Raylib.DrawTextEx(viFont, $"{stop.TimeText}  •  {stopTitle}", new Vector2(38, 30), 20f, 1f, ledCol);
		Raylib.DrawTextEx(viFont, GetCh2Objective(), new Vector2(38, 56), 18f, 1f, new Color(205, 212, 224, 220));

		// Thanh nhịp thở khi vào giai đoạn sinh tồn
		if (ch2CurrentAct == Ch2Act.SurvivalTiming)
		{
			float barW = 340f;
			float barH = 14f;
			float bx = (ScreenWidth - barW) * 0.5f;
			float by = ScreenHeight - 135f;

			string breathLabel = ch2IsExhausted
				? HT("GASPING FOR AIR — FACE FORWARD!", "HỤT HƠI — QUAY MẶT VỀ TRƯỚC LẤY HƠI!")
				: HT("COMPOSURE / BREATH", "NHỊP THỞ / BÌNH TĨNH");

			Color labelCol = ch2IsExhausted ? new Color(255, 70, 70, 255) : new Color(220, 228, 240, 230);
			float lw = Raylib.MeasureTextEx(viFont, breathLabel, 18f, 1f).X;
			Raylib.DrawTextEx(viFont, breathLabel, new Vector2((ScreenWidth - lw) * 0.5f, by - 24f), 18f, 1f, labelCol);

			Raylib.DrawRectangle((int)bx, (int)by, (int)barW, (int)barH, new Color(15, 18, 24, 210));
			Color fillCol = ch2IsExhausted ? new Color(235, 55, 55, 255) : new Color(95, 210, 235, 240);
			Raylib.DrawRectangle((int)bx, (int)by, (int)(barW * (ch2Breath / Ch2MaxBreath)), (int)barH, fillCol);
			Raylib.DrawRectangleLines((int)bx, (int)by, (int)barW, (int)barH, new Color(180, 195, 215, 180));

			string bellHint = HT("[SPACE] Ring Stop Bell (Get Off Now)", "[SPACE] Bấm chuông dừng xe khẩn cấp");
			float bw = Raylib.MeasureTextEx(viFont, bellHint, 17f, 1f).X;
			Raylib.DrawTextEx(viFont, bellHint, new Vector2((ScreenWidth - bw) * 0.5f, by + 22f), 17f, 1f, new Color(170, 178, 190, 185));
		}

		// Hộp phụ đề lời thoại phía dưới màn hình
		if (ch2SubtitleTimer > 0f && !string.IsNullOrEmpty(ch2ActiveLine))
		{
			float boxW = ScreenWidth * 0.64f;
			float boxX = (ScreenWidth - boxW) * 0.5f;
			float boxY = ScreenHeight - 92f;

			Raylib.DrawRectangle((int)boxX, (int)boxY, (int)boxW, 68, new Color(6, 8, 12, 210));
			Raylib.DrawRectangleLines((int)boxX, (int)boxY, (int)boxW, 68, new Color(110, 120, 140, 140));
			Raylib.DrawTextEx(viFont, ch2ActiveSpeaker, new Vector2(boxX + 18f, boxY + 8f), 18f, 1f, new Color(255, 225, 95, 255));
			Raylib.DrawTextEx(viFont, ch2ActiveLine, new Vector2(boxX + 18f, boxY + 34f), 20f, 1f, Color.RayWhite);
		}
	}
}