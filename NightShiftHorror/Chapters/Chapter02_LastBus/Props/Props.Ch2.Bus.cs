using System.Numerics;
using Raylib_cs;

partial class Props
{
    public static void DrawCh2BusInterior(float rearZ, bool lightsOn, float time, bool linhSeated, bool entityVisible, float entityZ)
    {
        const float halfW = 1.26f;
        const float roofY = 2.32f;
        const float frontZ = 4.6f;
        float length = frontZ - rearZ;
        float centerZ = (frontZ + rearZ) * 0.5f;

        Color floorCol = new(24, 26, 30, 255);
        Color wallCol = new(34, 38, 44, 255);
        Color roofCol = new(42, 46, 52, 255);
        Color metalCol = new(135, 142, 150, 255);

        // Sàn xe, trần xe và rãnh lối đi giữa
        Raylib.DrawCube(new Vector3(0f, -0.05f, centerZ), halfW * 2f, 0.1f, length, floorCol);
        Raylib.DrawCube(new Vector3(0f, 0.005f, centerZ), 0.58f, 0.01f, length - 0.4f, new Color(18, 20, 24, 255));
        Raylib.DrawCube(new Vector3(0f, roofY + 0.05f, centerZ), halfW * 2f, 0.1f, length, roofCol);

        // Vách hông dưới cửa sổ & khung trên cửa sổ
        Raylib.DrawCube(new Vector3(-halfW, 0.50f, centerZ), 0.08f, 1.00f, length, wallCol);
        Raylib.DrawCube(new Vector3(halfW, 0.50f, centerZ), 0.08f, 1.00f, length, wallCol);
        Raylib.DrawCube(new Vector3(-halfW, 2.08f, centerZ), 0.08f, 0.48f, length, wallCol);
        Raylib.DrawCube(new Vector3(halfW, 2.08f, centerZ), 0.08f, 0.48f, length, wallCol);

        // Cột khung cửa sổ dọc thân xe (co dãn theo rearZ)
        for (float z = frontZ - 0.6f; z >= rearZ; z -= 1.25f)
        {
            float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 6f) / 28f), 0.15f, 1f);
            Color pillarCol = FadeColor(new Color(28, 32, 38, 255), depthFade);
            Raylib.DrawCube(new Vector3(-halfW, 1.42f, z), 0.09f, 0.86f, 0.10f, pillarCol);
            Raylib.DrawCube(new Vector3(halfW, 1.42f, z), 0.09f, 0.86f, 0.10f, pillarCol);
        }
        
        // Vách đuôi xe buýt & kính hậu (lùi sâu khi kích hoạt ảo giác)
        Raylib.DrawCube(new Vector3(0f, 0.55f, rearZ), halfW * 2f, 1.10f, 0.10f, wallCol);
        Raylib.DrawCube(new Vector3(0f, 2.05f, rearZ), halfW * 2f, 0.54f, 0.10f, wallCol);
        Raylib.DrawCube(new Vector3(-halfW + 0.18f, 1.42f, rearZ), 0.36f, 0.80f, 0.10f, wallCol);
        Raylib.DrawCube(new Vector3(halfW - 0.18f, 1.42f, rearZ), 0.36f, 0.80f, 0.10f, wallCol);
        // Ánh đèn hậu đỏ hắt nhẹ ngoài kính sau
        Raylib.DrawCube(new Vector3(0f, 1.42f, rearZ - 0.04f), halfW * 2f - 0.72f, 0.76f, 0.02f, new Color(45, 10, 12, 110));

        // Băng ghế dài cuối xe sát vách hậu
        DrawCh2SeatRow(rearZ + 0.42f, isBackBench: true, 0.25f);

        // Các hàng ghế đôi dọc hai bên lối đi
        for (float z = 2.15f; z > rearZ + 1.05f; z -= 1.12f)
        {
            float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 5.5f) / 27f), 0.12f, 1f);
            DrawCh2SeatRow(z, isBackBench: false, depthFade);
        }

        // Thanh vịn trần & dây nắm đung đưa nhẹ theo nhịp xe
        float sway = MathF.Sin(time * 5.2f) * 0.025f;
        Raylib.DrawCube(new Vector3(-0.42f, roofY - 0.16f, centerZ), 0.03f, 0.03f, length - 0.8f, metalCol);
        Raylib.DrawCube(new Vector3(0.42f, roofY - 0.16f, centerZ), 0.03f, 0.03f, length - 0.8f, metalCol);

        for (float z = 2.6f; z > rearZ + 0.8f; z -= 1.15f)
        {
            float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 5.5f) / 27f), 0.12f, 1f);
            Color strapCol = FadeColor(new Color(175, 180, 185, 255), depthFade);
            Raylib.DrawCube(new Vector3(-0.42f + sway, roofY - 0.28f, z), 0.02f, 0.22f, 0.04f, strapCol);
            Raylib.DrawCube(new Vector3(0.42f + sway, roofY - 0.28f, z), 0.02f, 0.22f, 0.04f, strapCol);
        }

        // Bóng đèn huỳnh quang dọc trần xe
        for (float z = 3.2f; z > rearZ + 0.6f; z -= 2.4f)
        {
            float depthFade = Math.Clamp(1f - MathF.Max(0f, (-z - 5.0f) / 26f), 0.08f, 1f);
            Color tubeCol = lightsOn
                ? FadeColor(new Color(210, 238, 245, 255), depthFade)
                : new Color(25, 30, 34, 255);
            Raylib.DrawCube(new Vector3(0f, roofY - 0.02f, z), 0.14f, 0.04f, 1.15f, tubeCol);
        }

        // Buồng lái & đầu xe phía trước (Z > 2.7f)
        DrawCh2DriverCabin(frontZ, roofY, lightsOn);

        // Bóng thực thể áo mưa đứng giữa lối đi (khi xuất hiện)
        if (entityVisible)
        {
            if (linhSeated)
            {
                DrawCh2PassengerLinh(time);
            }
        }
    }

    static void DrawCh2SeatRow(float z, bool isBackBench, float brightness)
    {
        Color cushion = FadeColor(new Color(26, 52, 82, 255), brightness);
        Color frame = FadeColor(new Color(38, 42, 48, 255), brightness);
        Color rail = FadeColor(new Color(150, 158, 166, 255), brightness);

        if (isBackBench)
        {
            Raylib.DrawCube(new Vector3(0f, 0.44f, z), 2.36f, 0.12f, 0.48f, cushion);
            Raylib.DrawCube(new Vector3(0f, 0.82f, z - 0.20f), 2.36f, 0.68f, 0.10f, cushion);
            return;
        }

        // Ghế đôi bên trái (-X) và bên phải (+X)
        float[] sides = [-0.78f, 0.78f];
        for (int i = 0; i < sides.Length; i++)
        {
            float x = sides[i];
            Raylib.DrawCube(new Vector3(x, 0.22f, z), 0.72f, 0.40f, 0.42f, frame);
            Raylib.DrawCube(new Vector3(x, 0.45f, z), 0.82f, 0.10f, 0.46f, cushion);
            Raylib.DrawCube(new Vector3(x, 0.82f, z - 0.19f), 0.82f, 0.66f, 0.09f, cushion);
            Raylib.DrawCube(new Vector3(x, 1.17f, z - 0.19f), 0.84f, 0.04f, 0.04f, rail);
        }
    }

    static void DrawCh2DriverCabin(float frontZ, float roofY, bool lightsOn)
    {
        Color dashCol = new(22, 25, 30, 255);
        Color glassTint = new(18, 26, 34, 85);

        // Táp-lô & vô-lăng bên trái
        Raylib.DrawCube(new Vector3(0f, 0.58f, frontZ - 0.35f), 2.42f, 0.85f, 0.65f, dashCol);
        // Ánh sáng đồng hồ táp-lô xanh dịu
        Raylib.DrawCube(new Vector3(-0.68f, 1.02f, frontZ - 0.55f), 0.42f, 0.12f, 0.08f, new Color(40, 175, 130, 255));
        // Vô-lăng
        Raylib.DrawCylinder(new Vector3(-0.68f, 1.12f, frontZ - 0.75f), 0.22f, 0.22f, 0.03f, 16, new Color(18, 18, 20, 255));

        // Bảng đèn LED báo trạm trên trần đầu xe
        Raylib.DrawCube(new Vector3(0f, roofY - 0.18f, frontZ - 0.45f), 1.35f, 0.22f, 0.12f, new Color(14, 14, 16, 255));
        Raylib.DrawCube(new Vector3(0f, roofY - 0.18f, frontZ - 0.52f), 1.24f, 0.14f, 0.02f,
            lightsOn ? new Color(210, 65, 30, 255) : new Color(90, 20, 15, 255));

        // Vách ngăn sau lưng bác tài
        Raylib.DrawCube(new Vector3(-0.68f, 0.65f, 3.05f), 1.05f, 1.30f, 0.06f, new Color(32, 36, 42, 255));
        Raylib.DrawCube(new Vector3(-0.68f, 1.62f, 3.05f), 1.02f, 0.62f, 0.03f, glassTint);

        // Bóng lưng bác tài ngồi ghế lái
        Raylib.DrawCube(new Vector3(-0.68f, 0.92f, 3.45f), 0.48f, 0.62f, 0.26f, new Color(46, 56, 68, 255));
        Raylib.DrawSphere(new Vector3(-0.68f, 1.38f, 3.48f), 0.15f, new Color(145, 112, 92, 255));

        // Kính chắn gió phía trước & khung trên
        Raylib.DrawCube(new Vector3(0f, 2.12f, frontZ), 2.50f, 0.42f, 0.12f, new Color(28, 32, 38, 255));
        Raylib.DrawCube(new Vector3(-1.22f, 1.45f, frontZ), 0.10f, 1.05f, 0.12f, new Color(24, 28, 34, 255));
        Raylib.DrawCube(new Vector3(1.22f, 1.45f, frontZ), 0.10f, 1.05f, 0.12f, new Color(24, 28, 34, 255));
    }

    static void DrawCh2RaincoatSilhouette(float z, float time)
    {
        float twitch = MathF.Sin(time * 9f) * 0.015f;
        Color coatCol = new(14, 24, 28, 255);
        Color shadowFace = new(6, 8, 10, 255);

        // Thân áo mưa dài chạm gối
        Raylib.DrawCylinder(new Vector3(0f, 0.18f, z), 0.26f, 0.20f, 1.28f, 12, coatCol);
        // Mũ trùm đầu hơi nghiêng sang một bên
        Raylib.DrawSphere(new Vector3(0.05f + twitch, 1.56f, z), 0.17f, coatCol);
        Raylib.DrawSphere(new Vector3(0.04f + twitch, 1.55f, z + 0.06f), 0.12f, shadowFace);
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

    static void DrawCh2PassengerLinh(float time)
    {
        float sway = MathF.Sin(time * 2.1f) * 0.015f;
        Vector3 seatPos = new(-0.78f, 0.45f, 1.03f);

        // Áo khoác tối màu & ba lô đặt trên đùi
        Raylib.DrawCube(seatPos + new Vector3(0f, 0.34f, 0f), 0.36f, 0.52f, 0.24f, new Color(54, 48, 62, 255));
        Raylib.DrawCube(seatPos + new Vector3(0f, 0.24f, 0.20f), 0.28f, 0.30f, 0.18f, new Color(28, 32, 38, 255));
        // Đầu hơi tựa nhẹ vào thành cửa sổ ngủ gật
        Raylib.DrawSphere(seatPos + new Vector3(-0.08f + sway, 0.72f, 0.02f), 0.13f, new Color(175, 142, 122, 255));
        Raylib.DrawSphere(seatPos + new Vector3(-0.09f + sway, 0.74f, -0.02f), 0.14f, new Color(22, 20, 24, 255));
    }
}