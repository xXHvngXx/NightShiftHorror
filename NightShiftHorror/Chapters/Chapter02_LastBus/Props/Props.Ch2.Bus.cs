using System.Numerics;
using Raylib_cs;

partial class Props
{
    public const float Ch2GlbCabinFloorY = 0.68f;

    public static void DrawCh2BusInterior(
        float rearZ,
        bool lightsOn,
        float time,
        bool linhSeated,
        bool entityVisible,
        float entityZ,
        bool workerSeated = false,
        bool auntieSeated = false,
        bool linhPhoneOn = false)
    {
        Program.EnsureHomeBusModel();

        // Dùng model Scania .glb khi đã nạp và khoang xe chưa bị kéo dãn ảo giác
        bool useGlbBus = Program.homeBusModelLoaded && rearZ > -6.5f;
        float floorY = useGlbBus ? Ch2GlbCabinFloorY : 0f;

        if (useGlbBus)
        {
            Program.DrawHomeBusGlb(time, insideView: true);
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

        // Chỉ vẽ vỏ hộp, ghế cũ và thanh vịn khi fallback hoặc khi hành lang kéo dãn ảo giác (rearZ <= -6.5f)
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

            // Băng ghế dài cuối xe sát vách hậu
            DrawCh2SeatRow(rearZ + 0.55f, floorY, isBackBench: true, 0.25f);

            // Các hàng ghế đôi dọc hai bên lối đi
            for (float z = 2.05f; z > rearZ + 1.05f; z -= 1.12f)
            {
                float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 5.5f) / 27f), 0.12f, 1f);
                DrawCh2SeatRow(z, floorY, isBackBench: false, depthFade);
            }

            // Thanh vịn trần & dây nắm đung đưa nhẹ theo nhịp xe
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

        // Bóng đèn huỳnh quang dọc trần xe
        for (float z = 3.0f; z > rearZ + 0.6f; z -= 2.4f)
        {
            float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 5.0f) / 26f), 0.08f, 1f);
            Color tubeCol = lightsOn
                ? FadeColor(new Color(210, 238, 245, 255), depthFade)
                : new Color(25, 30, 34, 255);
            Raylib.DrawCube(new Vector3(0f, floorY + roofY - 0.02f, z), 0.14f, 0.04f, 1.10f, tubeCol);
        }

        // Buồng lái & Bác Ba tài xế
        DrawCh2DriverCabin(frontZ, floorY, roofY, lightsOn, time, useGlbBus);

        // Các hành khách đời thường theo từng khung giờ (22:30 - 23:12)
        DrawCh2CasualPassengers(floorY, time, workerSeated, auntieSeated, linhSeated, linhPhoneOn);

        // Thực thể áo mưa (xuất hiện từ 23:30 trở đi)
        if (entityVisible)
        {
            DrawCh2RaincoatSilhouette(entityZ, floorY, time, lightsOn);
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
        Color dashCol = new(22, 25, 30, 255);
        Color glassTint = new(18, 26, 34, 85);

        if (!useGlbBus)
        {
            Raylib.DrawCube(new Vector3(0f, floorY + 0.58f, frontZ - 0.35f), 2.36f, 0.85f, 0.65f, dashCol);
            Raylib.DrawCube(new Vector3(0f, floorY + 1.76f, frontZ), 2.44f, 0.38f, 0.12f, new Color(28, 32, 38, 255));
            Raylib.DrawCube(new Vector3(-1.18f, floorY + 1.22f, frontZ), 0.10f, 0.90f, 0.12f, new Color(24, 28, 34, 255));
            Raylib.DrawCube(new Vector3(1.18f, floorY + 1.22f, frontZ), 0.10f, 0.90f, 0.12f, new Color(24, 28, 34, 255));
        }

        // Đồng hồ táp-lô xanh dịu & vô-lăng
        Raylib.DrawCube(new Vector3(-0.66f, floorY + 0.96f, frontZ - 0.45f), 0.42f, 0.12f, 0.08f, new Color(40, 175, 130, 255));
        Raylib.DrawCylinder(new Vector3(-0.66f, floorY + 1.06f, frontZ - 0.65f), 0.22f, 0.22f, 0.03f, 16, new Color(18, 18, 20, 255));

        // Bảng đèn LED báo trạm trên trần đầu xe
        Raylib.DrawCube(new Vector3(0f, floorY + roofY - 0.16f, frontZ - 0.45f), 1.30f, 0.20f, 0.12f, new Color(14, 14, 16, 255));
        Raylib.DrawCube(new Vector3(0f, floorY + roofY - 0.16f, frontZ - 0.52f), 1.20f, 0.13f, 0.02f,
            lightsOn ? new Color(210, 65, 30, 255) : new Color(90, 20, 15, 255));

        // Vách ngăn sau lưng bác tài
        Raylib.DrawCube(new Vector3(-0.66f, floorY + 0.62f, 2.95f), 1.02f, 1.24f, 0.06f, new Color(32, 36, 42, 255));
        Raylib.DrawCube(new Vector3(-0.66f, floorY + 1.52f, 2.95f), 0.98f, 0.55f, 0.03f, glassTint);

        // Bác Ba (Tài xế) ngồi ghế lái
        Vector3 driverPos = new(-0.66f, floorY - 0.02f, 3.35f);
        Vector3? driverLook = MathF.Sin(time * 0.45f) > 0.75f
            ? new Vector3(-0.35f, floorY + 1.68f, 3.95f)
            : null;
        DrawSeatedPerson(
            pos: driverPos,
            yawDeg: 0f,
            shirt: new Color(54, 82, 118, 255),
            hair: new Color(175, 178, 185, 255),
            viewerPos: driverLook,
            faceId: FaceId.OldMan,
            isFemale: false
        );
    }

    static void DrawCh2CasualPassengers(float floorY, float time, bool hasWorker, bool hasAuntie, bool linhSeated, bool linhPhoneOn)
    {
        // 1. Anh công nhân ngồi hàng ghế trước bên phải (22:30 - 22:45)
        if (hasWorker)
        {
            Vector3 workerPos = new(0.74f, floorY - 0.02f, 2.05f);
            float nod = MathF.Sin(time * 1.1f) * 0.05f;
            DrawSeatedPerson(
                pos: workerPos,
                yawDeg: 0f,
                shirt: new Color(48, 76, 112, 255),
                hair: new Color(26, 26, 30, 255),
                viewerPos: workerPos + new Vector3(0.06f + nod, 0.90f, 0.55f),
                faceId: FaceId.Friend1,
                isFemale: false
            );
            Raylib.DrawCube(workerPos + new Vector3(0f, 0.66f, 0.25f), 0.30f, 0.22f, 0.16f, new Color(32, 34, 38, 255));
        }

        // 2. Cô khách đi chợ muộn ngồi hàng ghế giữa bên trái (22:30 - 23:00)
        if (hasAuntie)
        {
            Vector3 auntiePos = new(-0.74f, floorY - 0.02f, -0.19f);
            float lookOut = MathF.Sin(time * 0.6f) > 0.2f ? -0.45f : 0.15f;
            DrawSeatedPerson(
                pos: auntiePos,
                yawDeg: 0f,
                shirt: new Color(138, 78, 86, 255),
                hair: new Color(45, 38, 36, 255),
                viewerPos: auntiePos + new Vector3(lookOut, 1.32f, 0.65f),
                faceId: FaceId.YellowNormal,
                isFemale: true
            );
            Raylib.DrawCube(auntiePos + new Vector3(0.26f, 0.16f, 0.18f), 0.24f, 0.30f, 0.28f, new Color(165, 58, 52, 255));
        }

        // 3. Linh ngồi hàng ghế trước bên trái (22:30 - 23:12)
        if (linhSeated)
        {
            Vector3 linhPos = new(-0.74f, floorY - 0.02f, 0.93f);
            float nodSway = MathF.Sin(time * 1.4f) * 0.04f;
            Vector3 lookTarget = linhPhoneOn
                ? linhPos + new Vector3(0.02f, 1.02f, 0.42f)
                : linhPos + new Vector3(-0.14f + nodSway, 1.15f, 0.45f);

            DrawSeatedPerson(
                pos: linhPos,
                yawDeg: 0f,
                shirt: new Color(165, 145, 125, 255),
                hair: new Color(34, 24, 20, 255),
                viewerPos: lookTarget,
                faceId: FaceId.Girl,
                isFemale: true
            );

            Raylib.DrawCube(linhPos + new Vector3(0f, 0.68f, 0.24f), 0.26f, 0.28f, 0.16f, new Color(28, 32, 38, 255));

            if (linhPhoneOn)
            {
                Vector3 phonePos = linhPos + new Vector3(0.02f, 0.94f, 0.34f);
                Raylib.DrawCube(phonePos, 0.08f, 0.14f, 0.01f, new Color(190, 225, 255, 255));
                Raylib.DrawSphere(phonePos + new Vector3(0f, 0.04f, -0.04f), 0.14f, new Color(160, 210, 255, 38));
            }
        }
    }

    static void DrawCh2RaincoatSilhouette(float z, float floorY, float time, bool lightsOn)
    {
        if (z > -6.0f)
        {
            Vector3 seatPos = new(0.0f, floorY - 0.02f, z);
            Vector3 lookDown = seatPos + new Vector3(0f, 0.92f, 0.65f);
            DrawSeatedPerson(
                pos: seatPos,
                yawDeg: 0f,
                shirt: new Color(18, 30, 34, 255),
                hair: new Color(15, 15, 18, 255),
                viewerPos: lookDown,
                faceId: FaceId.StrangeMan,
                isFemale: false
            );
            return;
        }

        float proximity = Math.Clamp((z - (-31.5f)) / (-3.65f - (-31.5f)), 0f, 1f);
        float lunge = proximity * 0.85f;
        float twitch = 0.35f + proximity * 1.15f;
        float scream = Math.Clamp((proximity - 0.45f) / 0.55f, 0f, 1f);
        float bright = lightsOn ? (0.45f + proximity * 0.55f) : 0.06f;

        GhostModel.Draw(
            pos: new Vector3(0f, floorY + 0.01f, z),
            yawDeg: 0f,
            time: time,
            lungeProgress: lunge,
            twitchIntensity: twitch,
            screamAmount: scream,
            brightness: bright
        );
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