using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// TIDEFALL: Tetris where the sea fights back.
///
/// What is different from normal Tetris:
///  1. SAND GRAVITY  - clearing a row does not shift the rows above. Loose blocks fall cell by cell
///                     until they rest, which can complete more rows: a CHAIN (score x chain).
///  2. THE TIDE      - every few seconds a junk row with ONE gap pushes the whole stack up.
///                     The row under the board shows where the gap will be. Clearing a junk row pushes the tide back.
///  3. FLOW          - clearing rows fills a Flow meter. Spend it on:
///                       Q / E    MORPH   turn the falling piece into another shape
///                       SHIFT    CHRONO  slow gravity and the tide (drains while held)
///                       C        BLAST   wipe the bottom rows
///
/// Everything you see (board, HUD, title, game over) is built from code in BuildWorld(),
/// so the scene only needs this one component. The old canvas UI in the scene is hidden at runtime.
/// Uses the old Input class -> Project Settings > Player > Active Input Handling must be "Both".
/// </summary>
public class GameController : MonoBehaviour
{
    public enum Mode { Title, Playing, Flash, Settle, Over }

    [Header("Legacy scene objects (hidden at runtime, the new UI is built in code)")]
    public GridView boardView;
    public GridView nextView;
    public TMP_Text linesText;
    public TMP_Text levelText;
    public GameObject gameOverPanel;

    [Header("Board")]
    public int boardWidth = 10;
    public int boardHeight = 20;

    [Header("Falling")]
    public float startFallInterval = 0.8f;   // seconds per row at level 1
    public float minFallInterval = 0.07f;
    public int linesPerLevel = 10;
    public float softDropInterval = 0.04f;
    public float repeatDelay = 0.17f;        // hold left/right: wait before repeating
    public float repeatRate = 0.05f;         // then repeat this fast

    [Header("Tide")]
    public float tideStart = 22f;            // seconds between rising rows at level 1
    public float tideMin = 7f;
    public float tideStepPerLevel = 1.5f;
    public float tideRecede = 3f;            // seconds gained back for every junk row you clear

    [Header("Flow")]
    public float flowPerLine = 16f;
    public float morphCost = 25f;
    public float blastCost = 70f;
    public int blastRows = 3;
    public float chronoDrain = 30f;          // per second while SHIFT is held
    public float chronoSlow = 0.3f;          // gravity and tide run at this speed in CHRONO

    [Header("Resolve animation")]
    public float flashTime = 0.3f;
    public float settleStep = 0.055f;        // seconds per cell that loose blocks fall

    const int Junk = 8;                      // locked cell value for tide blocks (pieces are 1..7)
    const string BestKey = "tidefall_best";
    static readonly int[] LineScore = { 0, 100, 300, 500, 800 };

    // Rotation tries these offsets in order; first one that fits wins.
    static readonly Vector2Int[] Kicks =
    {
        new Vector2Int(0, 0), new Vector2Int(-1, 0), new Vector2Int(1, 0),
        new Vector2Int(-2, 0), new Vector2Int(2, 0), new Vector2Int(0, 1)
    };

    // palette
    static readonly Color Cyan = new Color(0.30f, 0.92f, 0.96f);
    static readonly Color Gold = new Color(1f, 0.83f, 0.38f);
    static readonly Color Dim = new Color(0.52f, 0.64f, 0.76f);
    static readonly Color JunkColor = new Color(0.36f, 0.45f, 0.62f);
    static readonly Color Water = new Color(0.22f, 0.62f, 0.95f);

    // ---- rules state
    int W, H;
    int[,] locked;                           // 0 = empty, 1..7 = piece type + 1, 8 = junk
    int curType;
    Vector2Int[] curCells;
    Vector2Int curPos;
    readonly List<int> bag = new List<int>();
    readonly List<int> queue = new List<int>();
    readonly List<int> flashRows = new List<int>();

    Mode mode = Mode.Title;
    bool paused;
    float fallTimer, repeatTimer, flashTimer, settleTimer, overDelay;
    int lastHoriz;

    int score, best, totalLines, chain;
    int level = 1;
    float fallInterval;
    float flow, flowShown;
    float tideTimer;
    int tideGap;
    bool chrono;
    bool resumePiece;                        // Tidal Blast keeps the falling piece

    // ---- view
    Transform root;
    Fx fx;
    Sfx sfx;
    int lastWarnSec = -1;                    // last whole second the tide-warning tick played for
    Camera cam;
    Vector3 origin = new Vector3(-4.5f, -9.0f, 0f);     // world position of cell (0,0)
    GridView board, tideView;
    readonly GridView[] previews = new GridView[3];
    SpriteRenderer frame, flowFill, tideFill;
    TextMeshPro scoreVal, bestVal, linesVal, levelVal, chainVal;
    TextMeshPro morphLine, chronoLine, blastLine;
    TextMeshPro overTitle, overScore, overBest, overLines;
    GameObject titleGroup, overGroup, pauseGroup;
    TextMeshPro titlePrompt;
    int shownScore, lastScoreShown = -1, lastLines = -1, lastLevel = -1, lastBest = -1, lastChain = -1;

    const float FlowBarLeft = 6.9f, FlowBarW = 6.0f;

    // read-only peeks (handy for tests and for other scripts)
    public Mode CurrentMode { get { return mode; } }
    public int Score { get { return score; } }
    public int Lines { get { return totalLines; } }

    // ================================================================ setup

    void Start()
    {
        W = boardWidth;
        H = boardHeight;
        locked = new int[W, H];
        HideLegacyUi();
        BuildWorld();
        best = PlayerPrefs.GetInt(BestKey, 0);
        ShowTitle();
    }

    void HideLegacyUi()
    {
        if (boardView != null) boardView.gameObject.SetActive(false);
        if (nextView != null) nextView.gameObject.SetActive(false);

        TMP_Text any = linesText != null ? linesText : levelText;
        if (any != null && any.canvas != null) any.canvas.rootCanvas.gameObject.SetActive(false);
        else if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    void FitCamera()
    {
        // 12.3 units tall frames the board + tide bar; widen if the window is narrow.
        cam.orthographicSize = Mathf.Max(12.3f, 14.4f / Mathf.Max(0.3f, cam.aspect));
    }

    void BuildWorld()
    {
        cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.05f, 0.12f);
        cam.transform.position = new Vector3(0f, -0.6f, -10f);
        FitCamera();

        root = new GameObject("TidefallWorld").transform;

        // deep-sea gradient
        const int strips = 24;
        for (int i = 0; i < strips; i++)
        {
            float k = i / (float)(strips - 1);                 // 0 = bottom, 1 = top
            Color c = Color.Lerp(new Color(0.02f, 0.20f, 0.28f), new Color(0.03f, 0.05f, 0.16f), k);
            UiKit.Rect(root, "Sea", new Vector2(0f, -24f + (i + 0.5f) * (48f / strips)), new Vector2(120f, 48f / strips + 0.05f), c, -100);
        }

        fx = root.gameObject.AddComponent<Fx>();
        fx.Init(cam, root);
        sfx = root.gameObject.AddComponent<Sfx>();      // synthesised sound, no audio files needed

        // board frame + backdrop
        Vector2 boardCenter = new Vector2(origin.x + (W - 1) / 2f, origin.y + (H - 1) / 2f);
        frame = UiKit.Rect(root, "Frame", boardCenter, new Vector2(W + 0.55f, H + 0.55f), new Color(0.25f, 0.85f, 0.9f, 0.7f), -22);
        UiKit.Rect(root, "Backdrop", boardCenter, new Vector2(W + 0.2f, H + 0.2f), new Color(0.01f, 0.03f, 0.09f, 1f), -21);

        board = GridView.Create("Board", root, W, H, 1f, new Color(1f, 1f, 1f, 0.035f), 0);
        board.transform.position = origin;

        // tide: preview row (shows the next gap) + progress bar + label under the board
        float rowY = origin.y - 1.5f, barY = origin.y - 2.55f;
        tideView = GridView.Create("TideRow", root, W, 1, 1f, new Color(1f, 1f, 1f, 0f), 0);
        tideView.transform.position = new Vector3(origin.x, rowY, 0f);
        UiKit.Rect(root, "TideBarBg", new Vector2(boardCenter.x, barY), new Vector2(W, 0.38f), new Color(0f, 0f, 0f, 0.6f), 9);
        tideFill = UiKit.Rect(root, "TideBar", new Vector2(boardCenter.x, barY), new Vector2(0.01f, 0.38f), Water, 10);
        UiKit.Label(root, "TideLabel", new Vector2(boardCenter.x, barY - 0.85f), "THE TIDE   |   DARK SLOT = NEXT GAP", 3.6f, Dim, TextAlignmentOptions.Center, 10);

        BuildLeftPanel();
        BuildRightPanel();
        BuildOverlays(boardCenter);
    }

    // A solid card: thin teal border, near-opaque dark body (so bubbles never show through).
    void Card(string name, float cx, float cy, float w, float h)
    {
        UiKit.Rect(root, name + "Border", new Vector2(cx, cy), new Vector2(w + 0.12f, h + 0.12f), new Color(0.25f, 0.8f, 0.88f, 0.45f), -24);
        UiKit.Rect(root, name, new Vector2(cx, cy), new Vector2(w, h), new Color(0.015f, 0.04f, 0.1f, 0.97f), -23);
    }

    void BuildLeftPanel()
    {
        const float x = -12.9f;
        Card("LeftCard", -9.9f, 0.5f, 7.2f, 21f);

        UiKit.Label(root, "Title", new Vector2(x, 9.3f), "TIDEFALL", 9.5f, Cyan, TextAlignmentOptions.Left, 10);
        UiKit.Label(root, "Tagline", new Vector2(x, 8.0f), "tetris vs the sea", 3.8f, Dim, TextAlignmentOptions.Left, 10);

        UiKit.Label(root, "ScoreL", new Vector2(x, 6.0f), "SCORE", 4.2f, Dim, TextAlignmentOptions.Left, 10);
        scoreVal = UiKit.Label(root, "ScoreV", new Vector2(x, 4.7f), "0", 11f, Color.white, TextAlignmentOptions.Left, 10);
        UiKit.Label(root, "BestL", new Vector2(x, 2.7f), "BEST", 4.2f, Dim, TextAlignmentOptions.Left, 10);
        bestVal = UiKit.Label(root, "BestV", new Vector2(x, 1.6f), "0", 7.5f, Gold, TextAlignmentOptions.Left, 10);
        UiKit.Label(root, "LinesL", new Vector2(x, -0.3f), "LINES", 4.2f, Dim, TextAlignmentOptions.Left, 10);
        linesVal = UiKit.Label(root, "LinesV", new Vector2(x, -1.4f), "0", 7.5f, Color.white, TextAlignmentOptions.Left, 10);
        UiKit.Label(root, "LevelL", new Vector2(x, -3.2f), "LEVEL", 4.2f, Dim, TextAlignmentOptions.Left, 10);
        levelVal = UiKit.Label(root, "LevelV", new Vector2(x, -4.3f), "1", 7.5f, Color.white, TextAlignmentOptions.Left, 10);
        UiKit.Label(root, "ChainL", new Vector2(x, -6.1f), "CHAIN", 4.2f, Dim, TextAlignmentOptions.Left, 10);
        chainVal = UiKit.Label(root, "ChainV", new Vector2(x, -7.2f), "-", 7.5f, Gold, TextAlignmentOptions.Left, 10);
    }

    // one row of "[KEY] description"
    TextMeshPro KeyRow(float x, float y, float chipW, string key, string text, Color textColor)
    {
        UiKit.Rect(root, "Chip", new Vector2(x + chipW / 2f, y), new Vector2(chipW, 0.78f), new Color(0.13f, 0.24f, 0.34f, 1f), 9);
        UiKit.Label(root, "Key", new Vector2(x + chipW / 2f, y), key, 3.6f, Color.white, TextAlignmentOptions.Center, 10);
        return UiKit.Label(root, "Desc", new Vector2(x + chipW + 0.35f, y), text, 4.2f, textColor, TextAlignmentOptions.Left, 10);
    }

    void BuildRightPanel()
    {
        const float x = 6.9f;
        Card("RightCard", 9.9f, 0.5f, 7.2f, 21f);

        // NEXT queue: one big preview, two small ones beside each other
        UiKit.Label(root, "NextL", new Vector2(x, 9.95f), "NEXT", 4.2f, Dim, TextAlignmentOptions.Left, 10);
        float[] cell = { 0.75f, 0.55f, 0.55f };
        float[] left = { x, x, x + 2.5f };
        float[] top = { 9.45f, 6.0f, 6.0f };
        for (int i = 0; i < 3; i++)
        {
            float size = cell[i] * 4f;
            UiKit.Rect(root, "PreviewBg", new Vector2(left[i] + size / 2f, top[i] - size / 2f), new Vector2(size + 0.15f, size + 0.15f), new Color(0.03f, 0.07f, 0.15f, 1f), -5);
            previews[i] = GridView.Create("Preview" + i, root, 4, 4, cell[i], new Color(1f, 1f, 1f, 0f), 0);
            previews[i].transform.position = new Vector3(left[i] + cell[i] / 2f, top[i] - size + cell[i] / 2f, 0f);
        }

        // FLOW meter
        UiKit.Label(root, "FlowL", new Vector2(x, 2.55f), "FLOW", 4.6f, Cyan, TextAlignmentOptions.Left, 10);
        UiKit.Rect(root, "FlowBg", new Vector2(x + FlowBarW / 2f, 1.6f), new Vector2(FlowBarW, 0.62f), new Color(0f, 0f, 0f, 0.7f), 9);
        flowFill = UiKit.Rect(root, "FlowFill", new Vector2(x, 1.6f), new Vector2(0.01f, 0.62f), Cyan, 10);
        UiKit.Rect(root, "MorphTick", new Vector2(x + FlowBarW * morphCost / 100f, 1.6f), new Vector2(0.07f, 0.95f), Color.white, 11);
        UiKit.Rect(root, "BlastTick", new Vector2(x + FlowBarW * blastCost / 100f, 1.6f), new Vector2(0.07f, 0.95f), Color.white, 11);

        morphLine = KeyRow(x, 0.15f, 2.7f, "Q / E", "MORPH  " + (int)morphCost, Dim);
        chronoLine = KeyRow(x, -1.0f, 2.7f, "SHIFT", "SLOW TIME", Dim);
        blastLine = KeyRow(x, -2.15f, 2.7f, "C", "BLAST  " + (int)blastCost, Dim);

        // controls
        Color keyC = new Color(1f, 0.85f, 0.45f);
        Color txt = new Color(0.78f, 0.86f, 0.94f);
        UiKit.Label(root, "CtlH", new Vector2(x, -3.9f), "CONTROLS", 3.8f, Dim, TextAlignmentOptions.Left, 10);
        string[,] rows =
        {
            { "A  D", "MOVE" }, { "W  X  Z", "ROTATE" }, { "S", "SOFT DROP" },
            { "SPACE", "SLAM DOWN" }, { "P", "PAUSE" }, { "R", "RESTART" }
        };
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            float y = -4.95f - i * 0.88f;
            UiKit.Label(root, "CtlK", new Vector2(x, y), rows[i, 0], 4f, keyC, TextAlignmentOptions.Left, 10);
            UiKit.Label(root, "CtlD", new Vector2(x + 2.7f, y), rows[i, 1], 4f, txt, TextAlignmentOptions.Left, 10);
        }
    }

    void BuildOverlays(Vector2 c)
    {
        Color shade = new Color(0.01f, 0.03f, 0.08f, 1f);
        Vector2 size = new Vector2(W + 0.2f, H + 0.2f);

        titleGroup = new GameObject("TitleScreen");
        titleGroup.transform.SetParent(root, false);
        UiKit.Rect(titleGroup.transform, "Shade", c, size, shade, 40);
        UiKit.Label(titleGroup.transform, "T", new Vector2(c.x, c.y + 6.8f), "TIDEFALL", 14f, Cyan, TextAlignmentOptions.Center, 41);
        UiKit.Label(titleGroup.transform, "S", new Vector2(c.x, c.y + 4.9f), "tetris, but the sea fights back", 4.4f, Dim, TextAlignmentOptions.Center, 41);
        Color body = new Color(0.9f, 0.95f, 1f);
        UiKit.Label(titleGroup.transform, "L1", new Vector2(c.x, c.y + 2.2f),
            "CLEAR A ROW and loose blocks\nfall like sand. Chains pay big.", 4.2f, body, TextAlignmentOptions.Center, 41);
        UiKit.Label(titleGroup.transform, "L2", new Vector2(c.x, c.y - 0.9f),
            "THE TIDE keeps rising: junk rows\nwith one gap. Clear them to hold it back.", 4.2f, body, TextAlignmentOptions.Center, 41);
        UiKit.Label(titleGroup.transform, "L3", new Vector2(c.x, c.y - 4.0f),
            "FLOW fills as you clear. Spend it:\nQ/E morph   SHIFT slow time   C blast", 4.2f, body, TextAlignmentOptions.Center, 41);
        titlePrompt = UiKit.Label(titleGroup.transform, "P", new Vector2(c.x, c.y - 7.6f), "PRESS SPACE TO DIVE", 5.4f, Gold, TextAlignmentOptions.Center, 41);

        overGroup = new GameObject("GameOverScreen");
        overGroup.transform.SetParent(root, false);
        UiKit.Rect(overGroup.transform, "Shade", c, size, shade, 40);
        overTitle = UiKit.Label(overGroup.transform, "T", new Vector2(c.x, c.y + 5.5f), "SWAMPED", 13f, new Color(1f, 0.45f, 0.45f), TextAlignmentOptions.Center, 41);
        overScore = UiKit.Label(overGroup.transform, "S", new Vector2(c.x, c.y + 1.8f), "SCORE 0", 8f, Color.white, TextAlignmentOptions.Center, 41);
        overBest = UiKit.Label(overGroup.transform, "B", new Vector2(c.x, c.y - 0.8f), "BEST 0", 5.6f, Gold, TextAlignmentOptions.Center, 41);
        overLines = UiKit.Label(overGroup.transform, "L", new Vector2(c.x, c.y - 3.0f), "LINES 0   LEVEL 1", 4.6f, Dim, TextAlignmentOptions.Center, 41);
        UiKit.Label(overGroup.transform, "R", new Vector2(c.x, c.y - 6.6f), "PRESS R TO DIVE AGAIN", 5f, Cyan, TextAlignmentOptions.Center, 41);

        pauseGroup = new GameObject("PauseScreen");
        pauseGroup.transform.SetParent(root, false);
        UiKit.Rect(pauseGroup.transform, "Shade", c, size, new Color(0.01f, 0.03f, 0.08f, 0.88f), 40);
        UiKit.Label(pauseGroup.transform, "T", new Vector2(c.x, c.y + 0.8f), "PAUSED", 12f, Color.white, TextAlignmentOptions.Center, 41);
        UiKit.Label(pauseGroup.transform, "S", new Vector2(c.x, c.y - 2.0f), "press P to continue", 4.6f, Dim, TextAlignmentOptions.Center, 41);

        titleGroup.SetActive(false);
        overGroup.SetActive(false);
        pauseGroup.SetActive(false);
    }

    // ================================================================ game flow

    void ShowTitle()
    {
        mode = Mode.Title;
        locked = new int[W, H];
        titleGroup.SetActive(true);
        overGroup.SetActive(false);
        pauseGroup.SetActive(false);
        bestVal.text = best.ToString();
    }

    public void StartRun()
    {
        locked = new int[W, H];
        bag.Clear();
        queue.Clear();
        flashRows.Clear();
        score = 0; shownScore = 0;
        totalLines = 0;
        level = 1;
        chain = 0;
        flow = 30f; flowShown = 30f;
        fallInterval = startFallInterval;
        lastHoriz = 0;
        paused = false;
        chrono = false;
        resumePiece = false;
        lastWarnSec = -1;
        sfx.Play(Sfx.Id.Start, 0.9f, 1f, false);
        FillQueue();
        tideGap = Random.Range(0, W);
        tideTimer = TideInterval();

        titleGroup.SetActive(false);
        overGroup.SetActive(false);
        pauseGroup.SetActive(false);
        fx.SetTint(0f);

        mode = Mode.Playing;
        SpawnPiece();
    }

    void SpawnPiece()
    {
        curType = queue[0];
        queue.RemoveAt(0);
        FillQueue();
        curCells = (Vector2Int[])TetrominoDefs.All[curType].cells.Clone();
        curPos = new Vector2Int(W / 2 - 1, H - 2);
        fallTimer = 0f;
        lastHoriz = 0;                             // a held key must not carry over and slide the new piece

        // New piece has no room -> the stack reached the top.
        if (!Fits(curCells, curPos)) EndGame();
    }

    void EndGame()
    {
        mode = Mode.Over;
        overDelay = 0.8f;                          // ignore keys briefly so a slam does not instantly restart
        chrono = false;
        fx.SetTint(0f);
        sfx.Play(Sfx.Id.Over, 1f, 1f, false);
        if (score > best)
        {
            best = score;
            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.Save();
            overBest.text = "NEW BEST " + best;
        }
        else overBest.text = "BEST " + best;
        overScore.text = "SCORE " + score;
        overLines.text = "LINES " + totalLines + "   LEVEL " + level;
        overGroup.SetActive(true);
        fx.AddTrauma(0.9f);
    }

    void FillQueue()
    {
        while (queue.Count < 5) queue.Add(DrawFromBag());
    }

    // 7-bag: every 7 pieces contains each tetromino exactly once, in random order.
    int DrawFromBag()
    {
        if (bag.Count == 0)
        {
            for (int i = 0; i < TetrominoDefs.All.Length; i++) bag.Add(i);
            for (int i = bag.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = bag[i]; bag[i] = bag[j]; bag[j] = tmp;
            }
        }
        int t = bag[bag.Count - 1];
        bag.RemoveAt(bag.Count - 1);
        return t;
    }

    float TideInterval()
    {
        return Mathf.Max(tideMin, tideStart - (level - 1) * tideStepPerLevel);
    }

    // ================================================================ update loop

    void Update()
    {
        FitCamera();
        float dt = Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.M)) sfx.ToggleMute();

        if (mode == Mode.Title)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) StartRun();
            titlePrompt.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
        }
        else if (mode == Mode.Over)
        {
            overDelay -= dt;
            if (overDelay <= 0f && (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space))) StartRun();
        }
        else
        {
            if (Input.GetKeyDown(KeyCode.R)) { StartRun(); return; }
            if (Input.GetKeyDown(KeyCode.P))
            {
                paused = !paused;
                pauseGroup.SetActive(paused);
                sfx.Play(Sfx.Id.Pause, 0.8f, paused ? 1f : 1.25f, false);
            }
            if (!paused)
            {
                switch (mode)
                {
                    case Mode.Flash: TickFlash(dt); break;
                    case Mode.Settle: TickSettle(dt); break;
                    default: TickPlaying(dt); break;
                }
            }
        }

        if (chrono && (mode != Mode.Playing || paused))   // slow-time only lives while actually playing
        {
            chrono = false;
            fx.SetTint(0f);
        }

        // background drone: rises with the tide timer, ducks on pause / title / game over
        bool inRun = mode == Mode.Playing || mode == Mode.Flash || mode == Mode.Settle;
        sfx.SetState(inRun ? 1f - Mathf.Clamp01(tideTimer / TideInterval()) : 0f, paused || !inRun);

        UpdateHud(dt);
        Redraw();
    }

    void TickPlaying(float dt)
    {
        // CHRONO: hold SHIFT to slow gravity and the tide, paid for with Flow.
        bool wantsChrono = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && flow > 0.5f;
        if (wantsChrono) flow = Mathf.Max(0f, flow - chronoDrain * dt);
        bool wasChrono = chrono;
        chrono = wantsChrono && flow > 0f;
        if (chrono != wasChrono) sfx.Play(chrono ? Sfx.Id.ChronoOn : Sfx.Id.ChronoOff, 0.8f, 1f, false);
        fx.SetTint(chrono ? 0.14f : 0f);
        float speed = chrono ? chronoSlow : 1f;

        HandleInput();
        if (mode != Mode.Playing) return;          // input locked the piece and started a resolve

        bool softDrop = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
        float interval = softDrop ? Mathf.Min(softDropInterval, fallInterval) : fallInterval / speed;

        fallTimer += dt;
        if (fallTimer >= interval)
        {
            fallTimer = 0f;
            if (!TryMove(0, -1)) LockPiece();
        }
        if (mode != Mode.Playing) return;

        tideTimer -= dt * speed;
        if (tideTimer < 3f && tideTimer > 0f)          // last 3 seconds: one tick per second, rising in pitch
        {
            int sec = Mathf.CeilToInt(tideTimer);
            if (sec != lastWarnSec)
            {
                lastWarnSec = sec;
                sfx.Play(Sfx.Id.Warn, 0.9f, 1f + (3 - sec) * 0.25f, false);
            }
        }
        if (tideTimer <= 0f) RiseTide();
    }

    void HandleInput()
    {
        int h = 0;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) h -= 1;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) h += 1;

        if (h != 0)
        {
            if (h != lastHoriz)
            {
                if (TryMove(h, 0)) sfx.Play(Sfx.Id.Move, 0.7f);
                repeatTimer = repeatDelay;
            }
            else
            {
                repeatTimer -= Time.deltaTime;
                if (repeatTimer <= 0f)
                {
                    if (TryMove(h, 0)) sfx.Play(Sfx.Id.Move, 0.5f);
                    repeatTimer = repeatRate;
                }
            }
        }
        lastHoriz = h;

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.W))
            TryRotate(true);
        if (Input.GetKeyDown(KeyCode.Z))
            TryRotate(false);

        if (Input.GetKeyDown(KeyCode.Q)) Morph(-1);
        if (Input.GetKeyDown(KeyCode.E)) Morph(1);

        if (Input.GetKeyDown(KeyCode.Space))
        {
            int dropped = 0;
            while (TryMove(0, -1)) dropped++;
            score += dropped * 2;
            fx.AddTrauma(0.12f + Mathf.Min(0.2f, dropped * 0.01f));
            LockPiece(true);
            return;
        }

        if (Input.GetKeyDown(KeyCode.C)) UseBlast();
    }

    // ================================================================ rules

    bool Fits(Vector2Int[] cells, Vector2Int pos)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            int x = pos.x + cells[i].x;
            int y = pos.y + cells[i].y;

            if (x < 0 || x >= W || y < 0) return false;   // walls and floor
            if (y >= H) continue;                         // above the board is allowed
            if (locked[x, y] != 0) return false;          // occupied
        }
        return true;
    }

    bool TryMove(int dx, int dy)
    {
        var p = new Vector2Int(curPos.x + dx, curPos.y + dy);
        if (!Fits(curCells, p)) return false;
        curPos = p;
        return true;
    }

    void TryRotate(bool clockwise)
    {
        if (!TetrominoDefs.All[curType].canRotate) return;

        var rotated = new Vector2Int[curCells.Length];
        for (int i = 0; i < curCells.Length; i++)
        {
            Vector2Int c = curCells[i];
            rotated[i] = clockwise ? new Vector2Int(c.y, -c.x) : new Vector2Int(-c.y, c.x);
        }

        for (int k = 0; k < Kicks.Length; k++)
        {
            Vector2Int p = curPos + Kicks[k];
            if (Fits(rotated, p))
            {
                curCells = rotated;
                curPos = p;
                sfx.Play(Sfx.Id.Rotate, 0.8f);
                return;
            }
        }
    }

    // MORPH: swap the falling piece for the previous / next shape. Costs Flow, fails if nothing fits.
    void Morph(int dir)
    {
        if (flow < morphCost) { Denied("NEED FLOW"); return; }

        int t = (curType + dir + TetrominoDefs.All.Length) % TetrominoDefs.All.Length;
        var cells = (Vector2Int[])TetrominoDefs.All[t].cells.Clone();
        for (int k = 0; k < Kicks.Length; k++)
        {
            Vector2Int p = curPos + Kicks[k];
            if (!Fits(cells, p)) continue;

            curType = t;
            curCells = cells;
            curPos = p;
            flow -= morphCost;
            Vector3 w = CellToWorld(curPos.x, curPos.y);
            fx.Burst(w, TetrominoDefs.All[t].color, 14, 5f);
            fx.AddTrauma(0.1f);
            sfx.Play(Sfx.Id.Morph);
            return;
        }
        Denied("NO ROOM");
    }

    void Denied(string text)
    {
        sfx.Play(Sfx.Id.Denied, 0.9f);
        fx.AddTrauma(0.12f);
        fx.Popup(CellToWorld(curPos.x, Mathf.Min(curPos.y + 2, H - 1)), text, new Color(1f, 0.5f, 0.5f), 4f);
    }

    void LockPiece(bool slam = false)
    {
        Color col = TetrominoDefs.All[curType].color;
        bool overflow = false;                     // part of the piece is still above the board
        for (int i = 0; i < curCells.Length; i++)
        {
            int x = curPos.x + curCells[i].x;
            int y = curPos.y + curCells[i].y;
            if (x >= 0 && x < W && y >= 0 && y < H)
            {
                locked[x, y] = curType + 1;
                fx.Burst(CellToWorld(x, y), col, 3, 3f);
            }
            else if (y >= H) overflow = true;
        }
        fx.AddTrauma(0.06f);
        if (overflow) { EndGame(); return; }       // locking above the top ends the game

        sfx.Play(slam ? Sfx.Id.Drop : Sfx.Id.Lock, slam ? 1f : 0.85f);
        chain = 0;
        if (!BeginFlash()) SpawnPiece();
    }

    // Finds full rows. If there are any, starts the flash and returns true.
    bool BeginFlash()
    {
        flashRows.Clear();
        for (int y = 0; y < H; y++)
        {
            bool full = true;
            for (int x = 0; x < W; x++)
                if (locked[x, y] == 0) { full = false; break; }
            if (full) flashRows.Add(y);
        }
        if (flashRows.Count == 0) return false;

        chain++;
        flashTimer = flashTime;
        mode = Mode.Flash;

        // clear sound: more rows = fuller sound, each chain step = two semitones higher
        int rowsNow = flashRows.Count;
        Sfx.Id clearId = rowsNow >= 4 ? Sfx.Id.Surge : rowsNow == 3 ? Sfx.Id.Clear3 : rowsNow == 2 ? Sfx.Id.Clear2 : Sfx.Id.Clear1;
        sfx.Play(clearId, 1f, Mathf.Pow(2f, 2f * Mathf.Min(chain - 1, 5) / 12f), false);
        return true;
    }

    void TickFlash(float dt)
    {
        flashTimer -= dt;
        if (flashTimer > 0f) return;

        int n = flashRows.Count;
        int junkRows = 0;
        for (int i = 0; i < n; i++)
        {
            int y = flashRows[i];
            bool hadJunk = false;
            for (int x = 0; x < W; x++)
            {
                int v = locked[x, y];
                if (v == Junk) hadJunk = true;
                fx.Burst(CellToWorld(x, y), CellColor(v), 3, 7f);
                locked[x, y] = 0;                  // sand gravity: just empty the row, no shifting
            }
            if (hadJunk) junkRows++;
        }

        // score, level, flow
        int pts = LineScore[Mathf.Min(n, 4)] * level * chain;
        score += pts;
        totalLines += n;
        int oldLevel = level;
        level = totalLines / linesPerLevel + 1;
        if (level > oldLevel) sfx.PlayLater(Sfx.Id.Level, 0.45f, 0.9f);
        fallInterval = Mathf.Max(minFallInterval, startFallInterval * Mathf.Pow(0.85f, level - 1));
        flow = Mathf.Min(100f, flow + flowPerLine * n * Mathf.Min(chain, 3));

        // feedback: bigger event, bigger shake
        float midY = 0f;
        for (int i = 0; i < n; i++) midY += flashRows[i];
        midY /= n;
        Vector3 at = CellToWorld(W / 2, Mathf.RoundToInt(midY));
        string label = n >= 4 ? "TIDAL SURGE!" : (chain > 1 ? "CHAIN x" + chain : "+" + pts);
        fx.Popup(at, label, chain > 1 || n >= 4 ? Gold : Color.white, chain > 1 || n >= 4 ? 6f : 5f);
        if (chain > 1 || n >= 4) fx.Popup(at + Vector3.down * 1.1f, "+" + pts, Color.white, 4f);
        fx.AddTrauma(0.22f + 0.1f * n + 0.08f * (chain - 1));

        if (junkRows > 0)
        {
            tideTimer = Mathf.Min(TideInterval(), tideTimer + tideRecede * junkRows);
            fx.Popup(at + Vector3.down * 2.2f, "TIDE RECEDES", Water, 4f);
        }

        flashRows.Clear();
        mode = Mode.Settle;
        settleTimer = settleStep;
        sfx.Play(Sfx.Id.Sand, 0.7f);               // the stack pours down like sand
    }

    // Loose blocks fall one cell per tick until nothing can move, then we look for new full rows.
    void TickSettle(float dt)
    {
        settleTimer -= dt;
        if (settleTimer > 0f) return;
        settleTimer = settleStep;

        if (GravityStep()) return;

        if (BeginFlash()) return;                  // the fall completed another row: chain!
        chain = 0;
        mode = Mode.Playing;
        if (resumePiece)
        {
            resumePiece = false;
            while (!Fits(curCells, curPos)) curPos.y++;   // never resume inside the stack
            fallTimer = 0f;
        }
        else SpawnPiece();
    }

    bool GravityStep()
    {
        bool moved = false;
        for (int y = 1; y < H; y++)                // bottom to top: every block drops at most one cell
        {
            for (int x = 0; x < W; x++)
            {
                if (locked[x, y] != 0 && locked[x, y - 1] == 0)
                {
                    locked[x, y - 1] = locked[x, y];
                    locked[x, y] = 0;
                    moved = true;
                }
            }
        }
        return moved;
    }

    // The tide pushes everything up one row and adds a junk row with a single gap.
    void RiseTide()
    {
        for (int x = 0; x < W; x++)
        {
            if (locked[x, H - 1] != 0) { EndGame(); return; }   // no room left to rise
        }

        for (int y = H - 1; y >= 1; y--)
            for (int x = 0; x < W; x++)
                locked[x, y] = locked[x, y - 1];
        for (int x = 0; x < W; x++)
        {
            locked[x, 0] = x == tideGap ? 0 : Junk;
            if (x != tideGap) fx.Burst(CellToWorld(x, 0), Water, 1, 4f);
        }
        tideGap = Random.Range(0, W);

        while (!Fits(curCells, curPos)) curPos.y++;   // lift the falling piece out of the water
        lastWarnSec = -1;
        sfx.Play(Sfx.Id.Tide, 1f, 1f, false);
        fx.AddTrauma(0.4f);
        fx.Popup(CellToWorld(W / 2, 2), "THE TIDE RISES", Water, 4.2f);
        tideTimer = TideInterval();
    }

    // TIDAL BLAST: wipes the bottom rows, then everything above falls like sand.
    void UseBlast()
    {
        if (flow < blastCost) { Denied("NEED FLOW"); return; }

        int rows = Mathf.Min(blastRows, H);
        bool anyBlocks = false;
        for (int y = 0; y < rows && !anyBlocks; y++)
            for (int x = 0; x < W; x++)
                if (locked[x, y] != 0) { anyBlocks = true; break; }
        if (!anyBlocks) { Denied("NOTHING TO BLAST"); return; }
        flow -= blastCost;
        sfx.Play(Sfx.Id.Blast, 1f, 1f, false);
        int counted = 0;
        for (int y = 0; y < rows; y++)
        {
            bool any = false;
            for (int x = 0; x < W; x++)
            {
                if (locked[x, y] == 0) continue;
                any = true;
                fx.Burst(CellToWorld(x, y), CellColor(locked[x, y]), 4, 9f);
                locked[x, y] = 0;
            }
            if (any) counted++;
        }
        totalLines += counted;
        score += counted * 50 * level;
        int levelBefore = level;
        level = totalLines / linesPerLevel + 1;
        if (level > levelBefore) sfx.PlayLater(Sfx.Id.Level, 0.7f, 0.9f);
        fallInterval = Mathf.Max(minFallInterval, startFallInterval * Mathf.Pow(0.85f, level - 1));

        fx.AddTrauma(0.7f);
        fx.Popup(CellToWorld(W / 2, rows + 1), "TIDAL BLAST", Cyan, 6f);

        chain = 0;
        resumePiece = true;                        // after the stack settles, the same piece carries on
        mode = Mode.Settle;
        settleTimer = settleStep;
    }

    // ================================================================ drawing

    Vector3 CellToWorld(int x, int y)
    {
        return new Vector3(origin.x + x, origin.y + y, 0f);
    }

    static Color CellColor(int v)
    {
        return v == Junk ? JunkColor : TetrominoDefs.All[v - 1].color;
    }

    void Redraw()
    {
        board.Clear();
        int top = -1;

        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < H; y++)
            {
                int v = locked[x, y];
                if (v == 0) continue;
                board.SetCell(x, y, CellColor(v));
                if (y > top) top = y;
            }
        }

        // rows about to clear pulse white
        if (mode == Mode.Flash)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 45f);
            for (int i = 0; i < flashRows.Count; i++)
                for (int x = 0; x < W; x++)
                    board.SetCell(x, flashRows[i], Color.Lerp(CellColor(locked[x, flashRows[i]]), Color.white, 0.55f + 0.45f * pulse));
        }

        if (mode == Mode.Playing)
        {
            Color col = TetrominoDefs.All[curType].color;

            // ghost: where the piece would land
            Vector2Int g = curPos;
            while (Fits(curCells, new Vector2Int(g.x, g.y - 1))) g.y -= 1;
            Color ghost = new Color(col.r, col.g, col.b, 0.28f);
            for (int i = 0; i < curCells.Length; i++)
                board.SetCell(g.x + curCells[i].x, g.y + curCells[i].y, ghost);

            for (int i = 0; i < curCells.Length; i++)
                board.SetCell(curPos.x + curCells[i].x, curPos.y + curCells[i].y, col);
        }

        DrawTide();
        DrawPreviews();

        // frame turns red and pulses when the stack is close to the top
        Color calm = new Color(0.25f, 0.85f, 0.9f, 0.7f);
        Color alarm = new Color(1f, 0.3f, 0.3f, 0.95f);
        bool danger = mode != Mode.Title && top >= H - 5;
        frame.color = danger ? Color.Lerp(calm, alarm, 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : calm;
    }

    // The row under the board: shows where the next gap will be and fills with water as the tide nears.
    void DrawTide()
    {
        tideView.Clear();
        if (mode == Mode.Title) return;

        float progress = 1f - Mathf.Clamp01(tideTimer / TideInterval());
        bool soon = tideTimer < 3f && mode != Mode.Over;
        float warn = soon ? 0.5f + 0.5f * Mathf.Sin(Time.time * 14f) : 0f;
        Color c = Color.Lerp(Water, new Color(1f, 0.45f, 0.4f), warn);
        c.a = 0.2f + 0.7f * progress;

        for (int x = 0; x < W; x++)
        {
            if (x == tideGap) tideView.SetCell(x, 0, new Color(1f, 1f, 1f, 0.05f));   // the gap stays dark
            else tideView.SetCell(x, 0, c);
        }
    }

    void DrawPreviews()
    {
        for (int i = 0; i < previews.Length; i++)
        {
            previews[i].Clear();
            if (mode == Mode.Title || queue.Count <= i) continue;
            var def = TetrominoDefs.All[queue[i]];
            Color c = def.color;
            c.a = i == 0 ? 1f : (i == 1 ? 0.7f : 0.45f);
            for (int k = 0; k < def.cells.Length; k++)
                previews[i].SetCell(def.cells[k].x + 1, def.cells[k].y + 1, c);
        }
    }

    // ================================================================ HUD

    void UpdateHud(float dt)
    {
        // score counts up like an odometer
        shownScore = (int)Mathf.MoveTowards(shownScore, score, Mathf.Max(1f, Mathf.Abs(score - shownScore) * 6f * dt));
        if (shownScore != lastScoreShown) { scoreVal.SetText("{0}", shownScore); lastScoreShown = shownScore; }
        if (totalLines != lastLines) { linesVal.SetText("{0}", totalLines); lastLines = totalLines; }
        if (level != lastLevel) { levelVal.SetText("{0}", level); lastLevel = level; }
        int bestNow = Mathf.Max(best, score);
        if (bestNow != lastBest) { bestVal.SetText("{0}", bestNow); lastBest = bestNow; }
        int chainShown = mode == Mode.Flash || mode == Mode.Settle ? chain : 0;
        if (chainShown != lastChain) { chainVal.text = chainShown > 1 ? "x" + chainShown : "-"; lastChain = chainShown; }

        // flow bar
        flowShown = Mathf.MoveTowards(flowShown, flow, 140f * dt);
        SetBar(flowFill, FlowBarLeft, FlowBarW, flowShown / 100f);
        flowFill.color = chrono ? Gold : Cyan;
        morphLine.color = flow >= morphCost ? Color.white : Dim;
        chronoLine.color = chrono ? Gold : (flow > 1f ? Color.white : Dim);
        blastLine.color = flow >= blastCost ? Color.white : Dim;

        // tide bar
        float progress = mode == Mode.Title ? 0f : 1f - Mathf.Clamp01(tideTimer / TideInterval());
        SetBar(tideFill, origin.x - 0.5f, W, progress);
    }

    static void SetBar(SpriteRenderer fill, float left, float width, float frac)
    {
        float w = Mathf.Max(0.01f, width * Mathf.Clamp01(frac));
        Vector3 p = fill.transform.localPosition;
        p.x = left + w / 2f;
        fill.transform.localPosition = p;
        Vector3 s = fill.transform.localScale;
        s.x = w;
        fill.transform.localScale = s;
    }
}
