using System.Numerics;
using Raylib_cs;

partial class Props
{
    public const float Ch2GlbCabinFloorY = 0.68f;
    const float Ch2NpcScale = 0.78f;          // Thu nhỏ tỷ lệ NPC cho vừa khít ghế & trần xe Scania .glb
    const float Ch2SeatSinkOffset = -0.16f;   // Hạ hông NPC xuống sát mặt nệm ghế, hết nổi lơ lửng

    internal static void DrawCh2BusInterior(
        float rearZ,
        bool lightsOn,
        float time,
        Program.Ch2PassengerState workerState,
        Program.Ch2PassengerState auntieState,
        Program.Ch2PassengerState linhState,
        bool linhPhoneOn,
        bool entityVisible,
        Program.Ch2PassengerState entityState,
        float entityZ,
        bool isIllusionMode)
    {
        Program.EnsureHomeBusModel();

        bool useGlbBus = Program.homeBusModelLoaded;
        float floorY = useGlbBus ? Ch2GlbCabinFloorY : 0f;

        // Tính hệ số kéo dãn trục Z của khoang xe dựa theo rearZ (từ 1.0x khi bình thường -> ~3.6x khi ảo giác)
        float stretchZ = 1.0f;
        if (rearZ < -5.2f)
        {
            stretchZ = 1.0f + Math.Clamp((-rearZ - 5.2f) / 10.5f, 0f, 2.8f);
        }

        if (useGlbBus)
        {
            Rlgl.PushMatrix();
            // Neo điểm cố định tại đầu xe (Z = 4.2f) để đầu xe & ghế Tú giữ nguyên vị trí, chỉ phần đuôi xe kéo dài hút về -Z
            const float anchorFrontZ = 4.2f;
            Rlgl.Translatef(0f, 0f, anchorFrontZ);
            Rlgl.Scalef(1f, 1f, stretchZ);
            Rlgl.Translatef(0f, 0f, -anchorFrontZ);

            Program.DrawHomeBusGlb(time, insideView: true);
            Rlgl.PopMatrix();

            Program.DrawHomeCh2WideRainAndHeadlights(time, drawRain: false);
        }

        const float halfW = 1.22f;
        const float roofY = 1.92f;
        const float frontZ = 4.25f;
        float length = frontZ - rearZ;
        float centerZ = (frontZ + rearZ) * 0.5f;

        Color floorCol = new(24, 26, 30, 255);
        Color wallCol = new(34, 38, 44, 255);
        Color roofCol = new(42, 46, 52, 255);
        Color metalCol = new(135, 142, 150, 255);

        // Chỉ vẽ khung hộp dự phòng khi máy không nạp được file .glb
        if (!useGlbBus)
        {
            Raylib.DrawCube(new Vector3(0f, floorY - 0.05f, centerZ), halfW * 2f, 0.1f, length, floorCol);
            Raylib.DrawCube(new Vector3(0f, floorY + 0.005f, centerZ), 0.58f, 0.01f, length - 0.4f, new Color(18, 20, 24, 255));
            Raylib.DrawCube(new Vector3(0f, floorY + roofY + 0.05f, centerZ), halfW * 2f, 0.1f, length, roofCol);

            Raylib.DrawCube(new Vector3(-halfW, floorY + 0.50f, centerZ), 0.08f, 1.00f, length, wallCol);
            Raylib.DrawCube(new Vector3(halfW, floorY + 0.50f, centerZ), 0.08f, 1.00f, length, wallCol);
            Raylib.DrawCube(new Vector3(-halfW, floorY + 1.72f, centerZ), 0.08f, 0.42f, length, wallCol);
            Raylib.DrawCube(new Vector3(halfW, floorY + 1.72f, centerZ), 0.08f, 0.42f, length, wallCol);

            for (float z = frontZ - 0.6f; z >= rearZ; z -= 1.25f)
            {
                float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 6f) / 28f), 0.15f, 1f);
                Color pillarCol = FadeColor(new Color(28, 32, 38, 255), depthFade);
                Raylib.DrawCube(new Vector3(-halfW, floorY + 1.22f, z), 0.09f, 0.72f, 0.10f, pillarCol);
                Raylib.DrawCube(new Vector3(halfW, floorY + 1.22f, z), 0.09f, 0.72f, 0.10f, pillarCol);
            }

            Raylib.DrawCube(new Vector3(0f, floorY + 0.55f, rearZ), halfW * 2f, 1.10f, 0.10f, wallCol);
            Raylib.DrawCube(new Vector3(0f, floorY + 1.70f, rearZ), halfW * 2f, 0.46f, 0.10f, wallCol);
            Raylib.DrawCube(new Vector3(-halfW + 0.18f, floorY + 1.22f, rearZ), 0.36f, 0.70f, 0.10f, wallCol);
            Raylib.DrawCube(new Vector3(halfW - 0.18f, floorY + 1.22f, rearZ), 0.36f, 0.70f, 0.10f, wallCol);
            Raylib.DrawCube(new Vector3(0f, floorY + 1.22f, rearZ - 0.04f), halfW * 2f - 0.72f, 0.68f, 0.02f, new Color(45, 10, 12, 110));

            DrawCh2SeatRow(rearZ + 0.55f, floorY, isBackBench: true, 0.25f);

            for (float z = 2.05f; z > rearZ + 1.05f; z -= 1.12f)
            {
                float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 5.5f) / 27f), 0.12f, 1f);
                DrawCh2SeatRow(z, floorY, isBackBench: false, depthFade);
            }

            float sway = MathF.Sin(time * 5.2f) * 0.025f;
            Raylib.DrawCube(new Vector3(-0.40f, floorY + roofY - 0.14f, centerZ), 0.03f, 0.03f, length - 0.8f, metalCol);
            Raylib.DrawCube(new Vector3(0.40f, floorY + roofY - 0.14f, centerZ), 0.03f, 0.03f, length - 0.8f, metalCol);

            for (float z = 2.5f; z > rearZ + 0.8f; z -= 1.15f)
            {
                float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 5.5f) / 27f), 0.12f, 1f);
                Color strapCol = FadeColor(new Color(175, 180, 185, 255), depthFade);
                Raylib.DrawCube(new Vector3(-0.40f + sway, floorY + roofY - 0.25f, z), 0.02f, 0.20f, 0.04f, strapCol);
                Raylib.DrawCube(new Vector3(0.40f + sway, floorY + roofY - 0.25f, z), 0.02f, 0.20f, 0.04f, strapCol);
            }
        }

        // Bóng đèn huỳnh quang dọc trần xe (soi sáng hành lang kéo dài)
        for (float z = 3.0f; z > rearZ + 0.6f; z -= 2.4f)
        {
            float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 8.0f) / 30f), 0.22f, 1f);
            Color tubeCol = lightsOn
                ? FadeColor(new Color(210, 238, 245, 255), depthFade)
                : new Color(25, 30, 34, 255);
            Raylib.DrawCube(new Vector3(0f, floorY + roofY - 0.02f, z), 0.14f, 0.04f, 1.10f, tubeCol);
        }

        // Buồng lái & Bác Ba tài xế
        DrawCh2DriverCabin(frontZ, floorY, roofY, lightsOn, time, useGlbBus);

        // Các hành khách đời thường
        DrawCh2CasualPassengers(floorY, time, workerState, auntieState, linhState, linhPhoneOn);

        // Thực thể áo mưa
        if (entityVisible)
        {
            DrawCh2RaincoatEntity(entityState, entityZ, floorY, time, lightsOn, isIllusionMode);
        }
    }

    static void DrawCh2SeatRow(float z, float floorY, bool isBackBench, float brightness)
    {
        Color cushion = FadeColor(new Color(26, 52, 82, 255), brightness);
        Color frame = FadeColor(new Color(38, 42, 48, 255), brightness);
        Color rail = FadeColor(new Color(150, 158, 166, 255), brightness);

        if (isBackBench)
        {
            Raylib.DrawCube(new Vector3(0f, floorY + 0.44f, z), 2.26f, 0.12f, 0.48f, cushion);
            Raylib.DrawCube(new Vector3(0f, floorY + 0.82f, z - 0.20f), 2.26f, 0.68f, 0.10f, cushion);
            return;
        }

        float[] sides = [-0.74f, 0.74f];
        for (int i = 0; i < sides.Length; i++)
        {
            float x = sides[i];
            Raylib.DrawCube(new Vector3(x, floorY + 0.22f, z), 0.70f, 0.40f, 0.42f, frame);
            Raylib.DrawCube(new Vector3(x, floorY + 0.45f, z), 0.80f, 0.10f, 0.46f, cushion);
            Raylib.DrawCube(new Vector3(x, floorY + 0.82f, z - 0.19f), 0.80f, 0.66f, 0.09f, cushion);
            Raylib.DrawCube(new Vector3(x, floorY + 1.17f, z - 0.19f), 0.82f, 0.04f, 0.04f, rail);
        }
    }

    static void DrawCh2DriverCabin(float frontZ, float floorY, float roofY, bool lightsOn, float time, bool useGlbBus)
    {
        // Xe buýt Việt Nam lưu thông bên phải -> ghế lái nằm bên TRÁI (+X = +0.66f)
        const float driverX = 0.66f;

        if (!useGlbBus)
        {
            Raylib.DrawCube(new Vector3(0f, floorY + 0.58f, frontZ - 0.35f), 2.36f, 0.85f, 0.65f, new Color(22, 25, 30, 255));
            Raylib.DrawCube(new Vector3(0f, floorY + 1.76f, frontZ), 2.44f, 0.38f, 0.12f, new Color(28, 32, 38, 255));
            Raylib.DrawCube(new Vector3(-1.18f, floorY + 1.22f, frontZ), 0.10f, 0.90f, 0.12f, new Color(24, 28, 34, 255));
            Raylib.DrawCube(new Vector3(1.18f, floorY + 1.22f, frontZ), 0.10f, 0.90f, 0.12f, new Color(24, 28, 34, 255));

            // Đồng hồ táp-lô & vô-lăng bên trái
            Raylib.DrawCube(new Vector3(driverX, floorY + 0.96f, frontZ - 0.45f), 0.42f, 0.12f, 0.08f, new Color(40, 175, 130, 255));
            Raylib.DrawCylinder(new Vector3(driverX, floorY + 1.06f, frontZ - 0.65f), 0.22f, 0.22f, 0.03f, 16, new Color(18, 18, 20, 255));

            // Vách ngăn sau lưng bác tài
            Raylib.DrawCube(new Vector3(driverX, floorY + 0.62f, 3.05f), 0.98f, 1.24f, 0.06f, new Color(32, 36, 42, 255));
            Raylib.DrawCube(new Vector3(driverX, floorY + 1.52f, 3.05f), 0.94f, 0.55f, 0.03f, new Color(18, 26, 34, 85));
        }

        // Bảng đèn LED báo trạm trên trần đầu xe
        Raylib.DrawCube(new Vector3(0f, floorY + roofY - 0.16f, frontZ - 0.48f), 1.26f, 0.18f, 0.10f, new Color(14, 14, 16, 255));
        Raylib.DrawCube(new Vector3(0f, floorY + roofY - 0.16f, frontZ - 0.54f), 1.16f, 0.11f, 0.02f,
            lightsOn ? new Color(225, 75, 35, 255) : new Color(90, 20, 15, 255));

        // Bác Ba (Tài xế) ngồi đúng ghế lái bên trái buồng lái Scania .glb
        float driverZ = useGlbBus ? 3.82f : 3.45f;
        float driverSeatY = floorY + (useGlbBus ? -0.10f : -0.14f);
        Vector3 driverPos = new(driverX, driverSeatY, driverZ);
        Vector3? driverLook = MathF.Sin(time * 0.45f) > 0.72f
            ? new Vector3(0.28f, floorY + 1.52f, driverZ + 0.55f)
            : null;

        DrawScaledSeatedPerson(
            pos: driverPos,
            yawDeg: 0f,
            shirt: new Color(54, 82, 118, 255),
            hair: new Color(175, 178, 185, 255),
            viewerPos: driverLook,
            faceId: FaceId.OldMan,
            isFemale: false,
            scale: Ch2NpcScale
        );
    }

    static void DrawCh2CasualPassengers(
        float floorY,
        float time,
        Program.Ch2PassengerState workerState,
        Program.Ch2PassengerState auntieState,
        Program.Ch2PassengerState linhState,
        bool linhPhoneOn)
    {
        // 1. Anh công nhân (ghế trước bên phải X = -0.64f)
        if (workerState.Mode != Program.Ch2TransitMode.Hidden)
        {
            if (workerState.Mode == Program.Ch2TransitMode.Seated)
            {
                Vector3 pos = new(workerState.Pos.X, floorY + Ch2SeatSinkOffset, workerState.Pos.Z);
                float nod = MathF.Sin(time * 1.1f) * 0.04f;
                DrawScaledSeatedPerson(
                    pos: pos,
                    yawDeg: 0f,
                    shirt: new Color(48, 76, 112, 255),
                    hair: new Color(26, 26, 30, 255),
                    viewerPos: pos + new Vector3(0.05f + nod, 0.78f, 0.50f),
                    faceId: FaceId.Friend1,
                    isFemale: false,
                    scale: Ch2NpcScale
                );
                // Ba lô đặt trên đùi
                Raylib.DrawCube(pos + new Vector3(0f, 0.56f, 0.22f), 0.24f, 0.18f, 0.14f, new Color(32, 34, 38, 255));
            }
            else
            {
                Vector3 walkPos = new(workerState.Pos.X, floorY, workerState.Pos.Z);
                DrawWalkingBusPerson(
                    pos: walkPos,
                    yawDeg: workerState.YawDeg,
                    walkPhase: workerState.WalkPhase,
                    shirt: new Color(48, 76, 112, 255),
                    pants: new Color(30, 34, 42, 255),
                    hair: new Color(26, 26, 30, 255),
                    isFemale: false,
                    isRaincoatEntity: false,
                    scale: Ch2NpcScale
                );
            }
        }

        // 2. Cô khách đi chợ muộn (ghế giữa bên trái X = +0.64f)
        if (auntieState.Mode != Program.Ch2TransitMode.Hidden)
        {
            if (auntieState.Mode == Program.Ch2TransitMode.Seated)
            {
                Vector3 pos = new(auntieState.Pos.X, floorY + Ch2SeatSinkOffset, auntieState.Pos.Z);
                float lookOut = MathF.Sin(time * 0.6f) > 0.2f ? 0.42f : -0.15f;
                DrawScaledSeatedPerson(
                    pos: pos,
                    yawDeg: 0f,
                    shirt: new Color(138, 78, 86, 255),
                    hair: new Color(45, 38, 36, 255),
                    viewerPos: pos + new Vector3(lookOut, 1.12f, 0.58f),
                    faceId: FaceId.YellowNormal,
                    isFemale: true,
                    scale: Ch2NpcScale
                );
                Raylib.DrawCube(pos + new Vector3(-0.22f, 0.18f, 0.16f), 0.20f, 0.24f, 0.22f, new Color(165, 58, 52, 255));
            }
            else
            {
                Vector3 walkPos = new(auntieState.Pos.X, floorY, auntieState.Pos.Z);
                DrawWalkingBusPerson(
                    pos: walkPos,
                    yawDeg: auntieState.YawDeg,
                    walkPhase: auntieState.WalkPhase,
                    shirt: new Color(138, 78, 86, 255),
                    pants: new Color(36, 36, 40, 255),
                    hair: new Color(45, 38, 36, 255),
                    isFemale: true,
                    isRaincoatEntity: false,
                    scale: Ch2NpcScale
                );
            }
        }

        // 3. Linh (ghế trước bên trái X = +0.64f)
        if (linhState.Mode != Program.Ch2TransitMode.Hidden)
        {
            if (linhState.Mode == Program.Ch2TransitMode.Seated)
            {
                Vector3 pos = new(linhState.Pos.X, floorY + Ch2SeatSinkOffset, linhState.Pos.Z);
                float nodSway = MathF.Sin(time * 1.4f) * 0.04f;
                Vector3 lookTarget = linhPhoneOn
                    ? pos + new Vector3(-0.02f, 0.88f, 0.38f)
                    : pos + new Vector3(0.14f + nodSway, 1.00f, 0.42f);

                DrawScaledSeatedPerson(
                    pos: pos,
                    yawDeg: 0f,
                    shirt: new Color(165, 145, 125, 255),
                    hair: new Color(34, 24, 20, 255),
                    viewerPos: lookTarget,
                    faceId: FaceId.Girl,
                    isFemale: true,
                    scale: Ch2NpcScale
                );

                Raylib.DrawCube(pos + new Vector3(0f, 0.58f, 0.20f), 0.22f, 0.22f, 0.14f, new Color(28, 32, 38, 255));

                if (linhPhoneOn)
                {
                    Vector3 phonePos = pos + new Vector3(-0.02f, 0.80f, 0.28f);
                    Raylib.DrawCube(phonePos, 0.07f, 0.12f, 0.01f, new Color(190, 225, 255, 255));
                    Raylib.DrawSphere(phonePos + new Vector3(0f, 0.03f, -0.03f), 0.11f, new Color(160, 210, 255, 38));
                }
            }
            else
            {
                Vector3 walkPos = new(linhState.Pos.X, floorY, linhState.Pos.Z);
                DrawWalkingBusPerson(
                    pos: walkPos,
                    yawDeg: linhState.YawDeg,
                    walkPhase: linhState.WalkPhase,
                    shirt: new Color(165, 145, 125, 255),
                    pants: new Color(45, 52, 68, 255),
                    hair: new Color(34, 24, 20, 255),
                    isFemale: true,
                    isRaincoatEntity: false,
                    scale: Ch2NpcScale
                );
            }
        }
    }

    static void DrawCh2RaincoatEntity(
        Program.Ch2PassengerState entityState,
        float entityZ,
        float floorY,
        float time,
        bool lightsOn,
        bool isIllusionMode)
    {
        // Giai đoạn 1 (23:30 - 23:37): Thực thể bước lên cửa trước và lầm lũi đi dọc lối đi ngang qua Tú
        if (!isIllusionMode && (entityState.Mode == Program.Ch2TransitMode.DoorStep || entityState.Mode == Program.Ch2TransitMode.WalkingAisle))
        {
            Vector3 walkPos = new(entityState.Pos.X, floorY, entityState.Pos.Z);
            DrawWalkingBusPerson(
                pos: walkPos,
                yawDeg: entityState.YawDeg,
                walkPhase: entityState.WalkPhase,
                shirt: new Color(16, 28, 32, 255),
                pants: new Color(12, 16, 20, 255),
                hair: new Color(14, 18, 22, 255),
                isFemale: false,
                isRaincoatEntity: true,
                scale: 0.84f
            );
            return;
        }

        // Giai đoạn 2 (23:37 - 00:00): Ngồi im lìm cúi gằm mặt ở băng ghế sau lưng Tú
        if (!isIllusionMode && entityZ > -6.0f)
        {
            Vector3 seatPos = new(0.0f, floorY + Ch2SeatSinkOffset, entityZ);
            Vector3 lookDown = seatPos + new Vector3(0f, 0.78f, 0.55f);
            DrawScaledSeatedPerson(
                pos: seatPos,
                yawDeg: 0f,
                shirt: new Color(18, 30, 34, 255),
                hair: new Color(15, 15, 18, 255),
                viewerPos: lookDown,
                faceId: FaceId.StrangeMan,
                isFemale: false,
                scale: Ch2NpcScale
            );
            return;
        }

        // Giai đoạn 3 (00:01+): Biến dạng thành thực thể ma quái truy đuổi dọc lối đi giữa xe
        float proximity = Math.Clamp((entityZ - (-26.0f)) / (-3.65f - (-26.0f)), 0f, 1f);
        float lunge = proximity * 0.85f;
        float twitch = 0.35f + proximity * 1.15f;
        float scream = Math.Clamp((proximity - 0.45f) / 0.55f, 0f, 1f);
        float bright = lightsOn ? (0.78f + proximity * 0.22f) : 0.14f;

        GhostModel.Draw(
            pos: new Vector3(0f, floorY + 0.02f, entityZ),
            yawDeg: 0f,
            time: time,
            lungeProgress: lunge,
            twitchIntensity: twitch,
            screamAmount: scream,
            brightness: bright
        );

        // Hào quang tối mờ & điểm sáng nhỏ ở tầm mắt giúp nhận diện bóng dáng thực thể từ xa trong khoang tối
        if (lightsOn)
        {
            Raylib.DrawSphere(new Vector3(0f, floorY + 1.38f, entityZ + 0.08f), 0.22f, new Color(190, 215, 225, 26));
        }
    }

    static void DrawScaledSeatedPerson(
        Vector3 pos,
        float yawDeg,
        Color shirt,
        Color hair,
        Vector3? viewerPos,
        FaceId faceId,
        bool isFemale,
        float scale)
    {
        Vector3? localViewer = viewerPos.HasValue ? (viewerPos.Value - pos) / scale : null;

        Rlgl.PushMatrix();
        Rlgl.Translatef(pos.X, pos.Y, pos.Z);
        Rlgl.Scalef(scale, scale, scale);
        DrawSeatedPerson(
            pos: Vector3.Zero,
            yawDeg: yawDeg,
            shirt: shirt,
            hair: hair,
            viewerPos: localViewer,
            faceId: faceId,
            isFemale: isFemale
        );
        Rlgl.PopMatrix();
    }

    static void DrawWalkingBusPerson(
        Vector3 pos,
        float yawDeg,
        float walkPhase,
        Color shirt,
        Color pants,
        Color hair,
        bool isFemale,
        bool isRaincoatEntity,
        float scale)
    {
        float swing = MathF.Sin(walkPhase) * 0.24f;
        float bob = MathF.Abs(MathF.Sin(walkPhase)) * 0.03f;
        Color skin = isRaincoatEntity ? new Color(115, 122, 128, 255) : new Color(216, 178, 148, 255);

        Rlgl.PushMatrix();
        Rlgl.Translatef(pos.X, pos.Y + bob, pos.Z);
        Rlgl.Rotatef(yawDeg, 0f, 1f, 0f);
        Rlgl.Scalef(scale, scale, scale);

        // Hai chân bước đi
        Raylib.DrawCube(new Vector3(-0.10f, 0.42f, swing * 0.45f), 0.13f, 0.82f, 0.14f, pants);
        Raylib.DrawCube(new Vector3(0.10f, 0.42f, -swing * 0.45f), 0.13f, 0.82f, 0.14f, pants);

        // Thân người (hoặc áo mưa dài trùm gối nếu là thực thể 23:30)
        if (isRaincoatEntity)
        {
            Raylib.DrawCube(new Vector3(0f, 0.96f, 0f), 0.46f, 1.06f, 0.28f, shirt);
            // Mũ trùm áo mưa che kín khuôn mặt
            Raylib.DrawCube(new Vector3(0f, 1.56f, -0.02f), 0.28f, 0.28f, 0.28f, shirt);
            Raylib.DrawCube(new Vector3(0f, 1.54f, 0.10f), 0.20f, 0.20f, 0.06f, new Color(8, 10, 12, 255));
        }
        else
        {
            float torsoW = isFemale ? 0.36f : 0.42f;
            Raylib.DrawCube(new Vector3(0f, 1.12f, 0f), torsoW, 0.62f, 0.22f, shirt);
            // Đầu & tóc
            Raylib.DrawSphere(new Vector3(0f, 1.56f, 0f), 0.12f, skin);
            Raylib.DrawSphere(new Vector3(0f, 1.59f, -0.02f), 0.125f, hair);
            if (isFemale)
            {
                Raylib.DrawCube(new Vector3(0f, 1.46f, -0.09f), 0.22f, 0.24f, 0.08f, hair);
            }
        }

        // Hai tay đánh nhẹ theo nhịp bước
        Raylib.DrawCube(new Vector3(-0.25f, 1.10f, -swing * 0.35f), 0.10f, 0.56f, 0.11f, shirt);
        Raylib.DrawCube(new Vector3(0.25f, 1.10f, swing * 0.35f), 0.10f, 0.56f, 0.11f, shirt);

        Rlgl.PopMatrix();
    }

    static Color FadeColor(Color c, float factor)
    {
        factor = Math.Clamp(factor, 0f, 1f);
        return new Color(
            (byte)(c.R * factor),
            (byte)(c.G * factor),
            (byte)(c.B * factor),
            c.A
        );
    }
}