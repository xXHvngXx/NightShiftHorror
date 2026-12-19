using System.Numerics;
using Raylib_cs;

partial class Program
{
    static int ScreenWidth = 1280;
    static int ScreenHeight = 720;
    const float NormalFov = 65.0f;
    const float TalkNpcFov = 58.0f;
    const float StepInterval = 0.46f;
    const float TypingSpeed = 38f;

    static RenderTexture2D sceneTarget;
    static Font viFont;
    static readonly Random rng = new();

    static Vector3 playerPos = new(-1.2f, 0f, -3.5f);
    static float camYaw = 0f;
    static float camPitch = -0.05f;
    static float currentBobOffset = 0f;

    static Camera3D camera = new()
    {
        Position = new Vector3(0.0f, 1.32f, -1.15f),
        Target = new Vector3(0.0f, 1.25f, 0.8f),
        Up = new Vector3(0.0f, 1.0f, 0.0f),
        FovY = NormalFov,
        Projection = CameraProjection.Perspective
    };

    static float stepTimer = 0f;
    static float walkBobTimer = 0f;

    static bool lieToMom = false;
    static bool readPoster = false;
    static bool readLogbook = false;
    static bool readMargin = false;
    static bool nameTag = false;
    static bool talkedMai = false;
    static bool recordingOn = false;
    static bool sharedLocation = false;
    static bool spoofAlertShown = false;
    static bool calledRealDung = false;
    static int greetedCount = 0;

    static int gameScene = -3;
    static int activeChapter = 1;
    static int cafeIndex = 0;
    static int cafeSubStep = 0;
    static bool isFadingOutCafe = false;
    static bool isCafeCutscene = false;
    static float cafeCutsceneTimer = 0f;
    static int introIndex = 0;
    static float fadeAlpha = 1.0f;

    static bool isPaused = false;
    static int pauseSelection = 0;
    static readonly string[] pauseOptions = ["Tiếp tục ca trực", "Chơi lại từ đầu", "Thoát trò chơi"];

    static int storyStep = -1;
    static float clockMinutes = 1128f;
    static string currentTime = "18:48";
    static string currentObjective = "Nói chuyện với Quản lý để nhận bàn giao ca";
    static bool isDoorLocked = false;
    static bool lightsOn = true;
    static bool noticedAnomaly = false;
    static float flickerTimer = 0f;
    static float phoneRingTimer = 0f;
    static float eventDelayTimer = 0f;
    static float heartbeatTimer = 0f;
    static float cameraShakeTimer = 0f;
    static int endingType = 0;

    static bool isWorkCutscene = false;
    static float workCutsceneTimer = 0f;

    static bool isDawnCutscene = false;
    static float dawnCutsceneTimer = 0f;
    static float dawnProgress = 0f;

    static bool npcActive = false;
    static bool npcIsGhostModel = false;
    static Vector3 npcPos = new(0f, 0f, 13.5f);
    static Vector3 npcTarget = new(0f, 0f, 13.5f);
    static Color npcShirtColor = Color.Blue;
    static Color npcHairColor = new(35, 35, 40, 255);
    static bool npcLeaving = false;
    static bool npcShouldLeaveAfterDialogue = false;
    static float npcYaw = 180f, npcWalkPhase = 0f, npcSwing = 0f;
    static FaceId npcFaceId = FaceId.None;
    static FearsBodySpec npcSpec = FearsBodySpec.Manager;

    static float npcGazeWeight = 0f;
    static float npcHeadYaw = 0f;
    static float npcHeadPitch = 0f;
    static float npcHeadRoll = 0f;
    static Vector2 npcEyeGaze = Vector2.Zero;

    static bool gameEnded = false;
    static bool isBadEnding = false;
    static string endingTitle = "";
    static string endingText = "";

    static bool isTalking = false;
    static bool isTalkingToNpc = false;
    static int dialogueStage = 0;
    static string currentSpeaker = "";
    static string fullText = "";
    static float visibleChars = 0f;
    static int lastSoundCharIndex = -1;
    static string[] currentOptions = [];
    static int selectedOption = 0;
    static string activeInteractId = "";
    static string subChoiceMode = "";

    static void Main()
    {
        Raylib.SetConfigFlags(ConfigFlags.UndecoratedWindow);
        Raylib.InitWindow(1280, 720, "Ca Trực Đêm - Night Shift Horror");
        Raylib.SetExitKey(KeyboardKey.Null);

        int monitor = Raylib.GetCurrentMonitor();
        int monW = Raylib.GetMonitorWidth(monitor);
        int monH = Raylib.GetMonitorHeight(monitor);
        if (monW > 0 && monH > 0)
        {
            ScreenWidth = monW;
            ScreenHeight = monH;
        }
        Raylib.SetWindowPosition(0, 0);
        Raylib.SetWindowSize(ScreenWidth, ScreenHeight);

        DisableIme();
        Raylib.InitAudioDevice();
        Raylib.SetTargetFPS(60);
        Raylib.EnableCursor();

        while (!Raylib.WindowShouldClose())
        {
            float dt = Math.Min(Raylib.GetFrameTime(), 0.05f);

            bool altEnter = (Raylib.IsKeyDown(KeyboardKey.LeftAlt) || Raylib.IsKeyDown(KeyboardKey.RightAlt))
                && Raylib.IsKeyPressed(KeyboardKey.Enter);
            if (Raylib.IsKeyPressed(KeyboardKey.F11) || altEnter)
            {
                Raylib.ToggleBorderlessWindowed();
            }

            // Chặn mở Pause Menu khi đang ở Loading Screen (-3), Home Screen (-2) hoặc Dev Scenes
            bool ch2Ended = activeChapter == 2 && ch2Ending != Ch2Ending.None;
            if (gameScene > -2 && !gameEnded && !ch2Ended && !jumpscareActive && !devGhostTalkActive && !devHomeArrivalActive && Raylib.IsKeyPressed(KeyboardKey.Escape))
            {
                TogglePauseMenu(!isPaused);
            }

            if (isPaused)
            {
                if (UpdateAndDrawPauseMenu()) break;
                continue;
            }

            if (UpdateAndDrawHealthWarning(dt))
            {
                continue;
            }

            if (gameScene == -3)
            {
                if (UpdateAndDrawBootLoadingScreen(dt)) break;
                continue;
            }

            if (activeChapter == 1 && gameScene >= 0 && !devGhostTalkActive && !devHomeArrivalActive)
            {
                HandleEndingDevShortcuts();
            }

            HandleDevGhostEncounterShortcut();
            if (devGhostTalkActive)
            {
                UpdateAndDrawDevGhostTalkScene(dt);
                continue;
            }

            HandleDevHomeArrivalShortcut();
            if (devHomeArrivalActive)
            {
                UpdateAndDrawDevHomeArrivalScene(dt);
                continue;
            }

            if (gameScene == -2)
            {
                if (DrawHomeScreen(dt)) break;
                continue;
            }

            if (activeChapter == 2)
            {
                UpdateAndDrawChapter2(dt);
                continue;
            }

            if (gameScene == -1)
            {
                DrawPhoneIntroScene(dt);
                continue;
            }

            if (gameScene == 0)
            {
                UpdateAndDrawCafeScene(dt);
                continue;
            }

            if (gameScene == 1)
            {
                UpdateAndDrawIntroMonologueScene(dt);
                continue;
            }

            if (gameScene == 3)
            {
                UpdateAndDrawMotorbikeScene(dt);
                continue;
            }

            UpdateAndDrawStoreGameplay(dt);
        }

        if (homeBusModelLoaded) Raylib.UnloadModel(homeBusModel);
        if (homeTargetLoaded) Raylib.UnloadRenderTexture(homeSceneTarget);
        if (devLowScreechLoaded && devLowScreechSound.FrameCount > 0) Raylib.UnloadSound(devLowScreechSound);
        Props.UnloadFaceTextures();
        Props.UnloadWorldTextures();
        GhostModel.Unload();
        UnloadJumpscareAudio();
        Raylib.UnloadRenderTexture(sceneTarget);
        Raylib.UnloadFont(viFont);
        UnloadAudio();
        UnloadDevGhostTalkResources();
        Raylib.CloseAudioDevice();
        UnloadCustomModels();
        Raylib.CloseWindow();
    }

    static unsafe void DisableIme()
    {
        NativeMethods.ImmAssociateContext((IntPtr)Raylib.GetWindowHandle(), IntPtr.Zero);
    }

    static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("imm32.dll")]
        public static extern IntPtr ImmAssociateContext(IntPtr hWnd, IntPtr hIMC);
    }
}