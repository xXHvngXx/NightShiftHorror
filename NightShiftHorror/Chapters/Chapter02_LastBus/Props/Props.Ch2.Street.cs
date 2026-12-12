using System.Numerics;
using Raylib_cs;

partial class Props
{
    static int StreetHash(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (int)(h & 0x7fffffff);
        }
    }

    // zone: 0 = Đô thị, 1 = Cầu Bình Triệu, 2 = Đường ven kênh ngoại ô
    static int GetStreetTileZone(int tileIndex, bool cityArea, int bridgeTileIndex)
    {
        if (bridgeTileIndex < 0)
            return cityArea ? 0 : 2;

        if (tileIndex < bridgeTileIndex) return 0;
        if (tileIndex < bridgeTileIndex + 7) return 1;
        return 2;
    }

    public static void DrawCh2NightEnvironment(float roadScroll, float time, bool cityArea = false, int bridgeTileIndex = -1)
    {
        const float roadWidth = 9.2f;
        const float sidewalkWidth = 3.2f;
        const float stripLen = 140f;
        const float minZ = -75f;
        const float maxZ = 65f;

        // 1. Mặt đường nhựa chính chuẩn Y = 0.0f
        Raylib.DrawCube(new Vector3(0f, -0.06f, -5f), roadWidth, 0.12f, stripLen, new Color(14, 16, 20, 255));

        // 2. Vạch kẻ đường cuộn mượt
        const float dashStep = 6.0f;
        float dashOffset = roadScroll % dashStep;
        for (float z = maxZ - dashOffset; z > minZ; z -= dashStep)
        {
            float fog = StreetDistanceFade(z);
            Color dashCol = FadeColor(new Color(170, 175, 182, 255), fog);
            Raylib.DrawCube(new Vector3(0f, 0.005f, z), 0.14f, 0.01f, 2.6f, dashCol);
        }

        // 3. Từng lát cắt cảnh quan neo cố định theo tileIndex (chuyển mượt từ Phố -> Cầu -> Kênh)
        const float plotStep = 6.5f;
        int baseTile = (int)MathF.Floor(roadScroll / plotStep);
        float fracOffset = roadScroll - baseTile * plotStep;
        int visiblePlots = (int)(stripLen / plotStep) + 2;

        for (int i = 0; i < visiblePlots; i++)
        {
            int tileIndex = baseTile - i;
            float z = maxZ - i * plotStep - fracOffset;
            if (z < minZ || z > maxZ) continue;

            float fog = StreetDistanceFade(z);
            int zone = GetStreetTileZone(tileIndex, cityArea, bridgeTileIndex);

            DrawStreetGroundSlice(zone, z, plotStep, roadWidth, sidewalkWidth, fog);

            if (zone == 0)
            {
                DrawStreetSidePlot(tileIndex, sideSign: -1, z, plotStep, fog, cityArea: true);
                DrawStreetSidePlot(tileIndex, sideSign: 1, z, plotStep, fog, cityArea: true);
            }
            else if (zone == 1)
            {
                DrawBridgeParapet(tileIndex, sideSign: -1, z, plotStep, fog);
                DrawBridgeParapet(tileIndex, sideSign: 1, z, plotStep, fog);
            }
            else
            {
                DrawStreetSidePlot(tileIndex, sideSign: -1, z, plotStep, fog, cityArea: false);
                DrawCanalGuardrail(tileIndex, z, plotStep, fog);
            }
        }

        // 4. Trụ đèn cao áp dọc đường
        const float lampStep = 19.5f;
        int baseLamp = (int)MathF.Floor(roadScroll / lampStep);
        float lampFrac = roadScroll - baseLamp * lampStep;
        int visibleLamps = (int)(stripLen / lampStep) + 2;

        for (int i = 0; i < visibleLamps; i++)
        {
            int lampId = baseLamp - i;
            float z = maxZ - i * lampStep - lampFrac;
            if (z < minZ || z > maxZ) continue;

            int approxTile = (int)MathF.Floor((roadScroll + (maxZ - z)) / plotStep);
            int zone = GetStreetTileZone(approxTile, cityArea, bridgeTileIndex);
            if (zone == 2 && (lampId % 2 != 0)) continue; // Ngoại ô đèn thưa hơn

            float fog = StreetDistanceFade(z);
            DrawStreetLampAndPole(lampId, sideSign: -1, z, fog, time, zone);
            if (zone == 0 || zone == 1)
            {
                DrawStreetLampAndPole(lampId, sideSign: 1, z, fog, time, zone);
            }
        }

        // 5. Hạt mưa rơi chéo bên ngoài cửa kính xe
        Color rainCol = new(155, 175, 200, 90);
        for (int i = 0; i < 110; i++)
        {
            float rx = ((StreetHash(i, 17) % 1600) / 100f) - 8.0f;
            if (MathF.Abs(rx) < 1.45f) rx += rx >= 0f ? 1.55f : -1.55f;

            float rz = 22f - ((StreetHash(i, 31) % 5600) / 100f + roadScroll * 0.85f) % 56f;
            float ry = 5.2f - ((time * 10.5f + (StreetHash(i, 53) % 100) * 0.05f) % 5.4f);

            Raylib.DrawLine3D(
                new Vector3(rx, ry, rz),
                new Vector3(rx - 0.08f, ry - 0.38f, rz - 0.24f),
                rainCol
            );
        }
    }

    static void DrawStreetGroundSlice(int zone, float z, float plotStep, float roadWidth, float sidewalkWidth, float fog)
    {
        Color curbCol = FadeColor(new Color(54, 58, 64, 255), fog);
        Color walkCol = FadeColor(new Color(30, 33, 38, 255), fog);
        Color waterCol = FadeColor(new Color(5, 11, 16, 255), fog);

        if (zone == 0)
        {
            // Đô thị: vỉa hè cả hai bên
            Raylib.DrawCube(new Vector3(-(roadWidth * 0.5f + sidewalkWidth * 0.5f), 0.04f, z), sidewalkWidth, 0.16f, plotStep + 0.04f, walkCol);
            Raylib.DrawCube(new Vector3(roadWidth * 0.5f + sidewalkWidth * 0.5f, 0.04f, z), sidewalkWidth, 0.16f, plotStep + 0.04f, walkCol);
            Raylib.DrawCube(new Vector3(-roadWidth * 0.5f, 0.06f, z), 0.14f, 0.18f, plotStep + 0.04f, curbCol);
            Raylib.DrawCube(new Vector3(roadWidth * 0.5f, 0.06f, z), 0.14f, 0.18f, plotStep + 0.04f, curbCol);
        }
        else if (zone == 1)
        {
            // Trên cầu: hành lang kỹ thuật hẹp + mặt sông tối hai bên dưới chân cầu
            Raylib.DrawCube(new Vector3(-(roadWidth * 0.5f + 0.45f), 0.06f, z), 0.9f, 0.18f, plotStep + 0.04f, curbCol);
            Raylib.DrawCube(new Vector3(roadWidth * 0.5f + 0.45f, 0.06f, z), 0.9f, 0.18f, plotStep + 0.04f, curbCol);
            Raylib.DrawCube(new Vector3(-12.5f, -0.45f, z), 14f, 0.05f, plotStep + 0.04f, waterCol);
            Raylib.DrawCube(new Vector3(12.5f, -0.45f, z), 14f, 0.05f, plotStep + 0.04f, waterCol);
        }
        else
        {
            // Ngoại ô ven kênh: bên phải là vỉa hè/đất, bên trái là mặt nước kênh
            Raylib.DrawCube(new Vector3(-(roadWidth * 0.5f + sidewalkWidth * 0.5f), 0.04f, z), sidewalkWidth, 0.16f, plotStep + 0.04f, walkCol);
            Raylib.DrawCube(new Vector3(-roadWidth * 0.5f, 0.06f, z), 0.14f, 0.18f, plotStep + 0.04f, curbCol);
            Raylib.DrawCube(new Vector3(roadWidth * 0.5f + 0.55f, 0.02f, z), 1.1f, 0.12f, plotStep + 0.04f, FadeColor(new Color(16, 22, 18, 255), fog));
            Raylib.DrawCube(new Vector3(12.0f, -0.28f, z), 13.5f, 0.05f, plotStep + 0.04f, waterCol);
        }
    }

    static void DrawBridgeParapet(int tileIndex, int sideSign, float z, float plotStep, float fog)
    {
        float railX = sideSign * 5.25f;
        Color concreteCol = FadeColor(new Color(48, 52, 58, 255), fog);
        Color steelCol = FadeColor(new Color(74, 80, 88, 255), fog);

        // Thành cầu bê tông + thanh thép trên cùng
        Raylib.DrawCube(new Vector3(railX, 0.52f, z), 0.28f, 1.04f, plotStep + 0.04f, concreteCol);
        Raylib.DrawCube(new Vector3(railX, 1.14f, z), 0.12f, 0.10f, plotStep + 0.04f, steelCol);

        // Trụ đèn/trụ cầu nhô cao định kỳ
        if (tileIndex % 2 == 0)
        {
            Raylib.DrawCube(new Vector3(railX, 0.72f, z), 0.42f, 1.44f, 0.46f, concreteCol);
        }
    }

    static float StreetDistanceFade(float z)
    {
        if (z > 42f) return Math.Clamp((65f - z) / 23f, 0f, 1f);
        if (z < -42f) return Math.Clamp((z - (-75f)) / 33f, 0f, 1f);
        return 1f;
    }

    static void DrawStreetSidePlot(int tileIndex, int sideSign, float z, float plotStep, float fog, bool cityArea)
    {
        int h1 = StreetHash(tileIndex, sideSign * 13 + 7);
        int h2 = StreetHash(tileIndex, sideSign * 29 + 19);
        int h3 = StreetHash(tileIndex, sideSign * 47 + 31);

        if (!cityArea && (h1 % 3 != 0))
        {
            DrawSuburbTreeAndWall(sideSign, z, plotStep, fog, h2);
            return;
        }

        float depth = 5.4f + (h1 % 22) * 0.12f;
        float width = plotStep - 0.18f;
        int floors = cityArea ? (2 + (h2 % 4)) : (1 + (h2 % 2));
        float height = floors * 3.1f + (h3 % 10) * 0.08f;

        float centerX = sideSign * (6.2f + depth * 0.5f);
        float frontFaceX = sideSign * 6.2f;

        Color[] wallPalette =
        [
            new Color(32, 36, 42, 255),
            new Color(40, 38, 36, 255),
            new Color(28, 34, 40, 255),
            new Color(44, 42, 40, 255),
            new Color(34, 32, 38, 255)
        ];
        Color wallCol = FadeColor(wallPalette[h1 % wallPalette.Length], fog);
        Color trimCol = FadeColor(new Color(20, 22, 26, 255), fog);

        Raylib.DrawCube(new Vector3(centerX, height * 0.5f, z), depth, height, width, wallCol);

        for (int f = 1; f <= floors; f++)
        {
            float fy = f * 3.1f;
            Raylib.DrawCube(new Vector3(frontFaceX - sideSign * 0.22f, fy, z), 0.45f, 0.16f, width + 0.08f, trimCol);

            int winSeed = StreetHash(tileIndex * 7 + f, sideSign * 53);
            bool lit = cityArea ? (winSeed % 7 == 0) : (winSeed % 14 == 0);
            Color winCol = lit
                ? FadeColor(new Color(235, 195, 115, 255), fog)
                : FadeColor(new Color(14, 18, 24, 255), fog);

            float winY = fy - 1.45f;
            Raylib.DrawCube(new Vector3(frontFaceX - sideSign * 0.02f, winY, z - width * 0.22f), 0.06f, 1.15f, 0.95f, winCol);
            Raylib.DrawCube(new Vector3(frontFaceX - sideSign * 0.02f, winY, z + width * 0.22f), 0.06f, 1.15f, 0.95f, winCol);
        }

        Color shutterCol = FadeColor(new Color(24, 28, 33, 255), fog);
        Raylib.DrawCube(new Vector3(frontFaceX - sideSign * 0.03f, 1.25f, z), 0.08f, 2.35f, width * 0.72f, shutterCol);

        if (cityArea && h3 % 3 == 0)
        {
            bool neonOn = (h3 % 6 == 0);
            Color signCol = neonOn
                ? FadeColor(new Color(45, 130, 155, 255), fog)
                : FadeColor(new Color(38, 32, 34, 255), fog);
            Raylib.DrawCube(new Vector3(frontFaceX - sideSign * 0.12f, 2.75f, z), 0.14f, 0.55f, width * 0.65f, signCol);
        }
    }

    static void DrawCanalGuardrail(int tileIndex, float z, float plotStep, float fog)
    {
        const float railX = 4.95f;
        Color postCol = FadeColor(new Color(42, 46, 52, 255), fog);
        Color beamCol = FadeColor(new Color(56, 62, 68, 255), fog);

        Raylib.DrawCube(new Vector3(railX, 0.42f, z), 0.22f, 0.84f, 0.26f, postCol);
        Raylib.DrawCube(new Vector3(railX, 0.68f, z), 0.16f, 0.22f, plotStep + 0.04f, beamCol);
        Raylib.DrawCube(new Vector3(railX, 0.34f, z), 0.14f, 0.16f, plotStep + 0.04f, postCol);

        if (StreetHash(tileIndex, 91) % 2 == 0)
        {
            Raylib.DrawCube(new Vector3(railX - 0.09f, 0.68f, z), 0.02f, 0.10f, 0.18f, FadeColor(new Color(220, 140, 45, 255), fog));
        }
    }

    static void DrawSuburbTreeAndWall(int sideSign, float z, float plotStep, float fog, int seed)
    {
        float wallX = sideSign * 6.3f;
        Raylib.DrawCube(new Vector3(wallX, 0.85f, z), 0.22f, 1.7f, plotStep - 0.1f, FadeColor(new Color(28, 32, 34, 255), fog));

        float treeX = sideSign * (5.35f + (seed % 10) * 0.06f);
        float trunkH = 2.6f + (seed % 8) * 0.15f;
        Raylib.DrawCylinder(new Vector3(treeX, 0f, z), 0.16f, 0.22f, trunkH, 8, FadeColor(new Color(32, 26, 22, 255), fog));
        Raylib.DrawSphere(new Vector3(treeX, trunkH + 0.9f, z), 1.45f, FadeColor(new Color(14, 28, 19, 255), fog));
        Raylib.DrawSphere(new Vector3(treeX + sideSign * 0.4f, trunkH + 1.5f, z + 0.35f), 1.15f, FadeColor(new Color(18, 34, 23, 255), fog));
    }

    static void DrawStreetLampAndPole(int lampId, int sideSign, float z, float fog, float time, int zone)
    {
        float poleX = sideSign * 4.85f;
        const float poleH = 6.4f;

        Color poleCol = FadeColor(new Color(44, 48, 54, 255), fog);
        Raylib.DrawCylinder(new Vector3(poleX, 0f, z), 0.08f, 0.11f, poleH, 8, poleCol);

        float armLen = 1.65f;
        Raylib.DrawCube(new Vector3(poleX - sideSign * (armLen * 0.5f), poleH - 0.08f, z), armLen, 0.08f, 0.08f, poleCol);

        int h = StreetHash(lampId, sideSign * 17);
        bool deadLamp = (zone == 2) && (h % 3 == 0);
        if (deadLamp) return;

        bool faulty = (zone == 2) && (h % 4 == 0);
        float pulse = faulty ? (0.35f + 0.65f * MathF.Abs(MathF.Sin(time * 11f + lampId))) : 1.0f;

        Vector3 bulbPos = new(poleX - sideSign * (armLen - 0.15f), poleH - 0.18f, z);
        Color bulbCol = FadeColor(new Color(255, 218, 145, 255), fog * pulse);
        Raylib.DrawCube(bulbPos, 0.38f, 0.10f, 0.22f, bulbCol);

        if (fog > 0.15f)
        {
            Raylib.BeginBlendMode(BlendMode.Additive);
            Raylib.DrawSphere(bulbPos, 0.42f, new Color(255, 210, 130, (int)(36 * fog * pulse)));
            Raylib.DrawCylinderEx(
                bulbPos,
                new Vector3(bulbPos.X - sideSign * 0.4f, 0.02f, z),
                0.15f, 2.35f, 12,
                new Color(255, 215, 145, (int)(14 * fog * pulse))
            );
            Raylib.EndBlendMode();
        }
    }
}