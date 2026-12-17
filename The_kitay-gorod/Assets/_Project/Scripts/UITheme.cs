using UnityEngine;

public static class UITheme
{
    public static bool IsEnglish = true;

    // Leave room for the widest dialogue (760 units) and for the HUD above it.
    public static float ScaleFor(float width, float height)
    {
        float fit = Mathf.Min(width / 800f, height / 580f);
        return Mathf.Min(fit, Mathf.Max(1f, Mathf.Min(width / 1440f, height / 900f)));
    }

    static float Scale => ScaleFor(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
    public static float Width => Screen.width / Scale;
    public static float Height => Screen.height / Scale;

    public readonly struct Viewport : System.IDisposable
    {
        readonly Matrix4x4 previous;

        public Viewport(float scale)
        {
            previous = GUI.matrix;
            GUI.matrix = previous * Matrix4x4.Scale(new Vector3(scale, scale, 1));
        }

        public void Dispose() => GUI.matrix = previous;
    }

    public static Viewport BeginViewport() => new Viewport(Scale);

    public static string Tr(string ru, string en)
    {
        return IsEnglish ? en : ru;
    }
    public static string TrStreet(string raw)
    {
        if (!IsEnglish || string.IsNullOrEmpty(raw)) return raw;
        return raw
            .Replace("Большой Спасоглинищевский пер.", "B. Spasoglinishchevsky Ln.")
            .Replace("Б. Спасоглин. пер.", "B. Spasoglin. Ln.")
            .Replace("Спасоглинищевский", "Spasoglin.")
            .Replace("Старосадский пер.", "Starosadsky Ln.")
            .Replace("Петроверигский пер.", "Petroverigsky Ln.")
            .Replace("Лубянский проезд", "Lubyansky Dr.")
            .Replace("Лубянский пр-д", "Lubyansky Dr.")
            .Replace("Китайгородский проезд", "Kitaygorodsky Dr.")
            .Replace("Китайгородский пр-д", "Kitaygorodsky Dr.")
            .Replace("Колпачный пер.", "Kolpachny Ln.")
            .Replace("Хохловский пер.", "Khokhlovsky Ln.")
            .Replace("Подкопаевский пер.", "Podkopaevsky Ln.")
            .Replace("Певческий пер.", "Pevchesky Ln.")
            .Replace("Армянский пер.", "Armyansky Ln.")
            .Replace("Кривоколенный пер.", "Krivokolenny Ln.")
            .Replace("Потаповский пер.", "Potapovsky Ln.")
            .Replace("Лучников пер.", "Luchnikov Ln.")
            .Replace("Малый Златоустинский пер.", "M. Zlatoustinsky Ln.")
            .Replace("Большой Златоустинский пер.", "B. Zlatoustinsky Ln.")
            .Replace("Б. Златоустинский пер.", "B. Zlatoustinsky Ln.")
            .Replace("Большой Черкасский пер.", "B. Cherkassky Ln.")
            .Replace("Б. Черкасский пер.", "B. Cherkassky Ln.")
            .Replace("Малый Черкасский пер.", "M. Cherkassky Ln.")
            .Replace("ул. Маросейка", "Maroseyka St.")
            .Replace("ул. Покровка", "Pokrovka St.")
            .Replace("ул. Солянка", "Solyanka St.")
            .Replace("ул. Забелина", "Zabelina St.")
            .Replace("ул. Ильинка", "Ilyinka St.")
            .Replace("ул. Варварка", "Varvarka St.")
            .Replace("ул. Мясницкая", "Myasnitskaya St.")
            .Replace("Новая площадь", "Novaya Sq.")
            .Replace("Старая площадь", "Staraya Sq.")
            .Replace("Славянская площадь", "Slavyanskaya Sq.")
            .Replace("ул. ", "St. ")
            .Replace("пер.", "Ln.")
            .Replace("пр-д", "Dr.")
            .Replace("проезд", "Dr.");
    }

    public static string TrAddress(string raw)
    {
        if (!IsEnglish || string.IsNullOrEmpty(raw)) return raw;
        return TrStreet(raw).Replace("д. ", "No. ").Replace("д.", "No. ")
            .Replace("стр.", "Bldg.").Replace("А", "A");
    }

    private static Texture2D whiteTex;
    private static GUIStyle titleStyle;
    private static GUIStyle subStyle;
    private static GUIStyle bodyStyle;
    private static GUIStyle badgeStyle;
    private static GUIStyle btnStyle;
    private static GUIStyle btnAltStyle;

    public static readonly Color BgDark = new Color(0.11f, 0.09f, 0.08f, 0.95f);
    public static readonly Color BgCard = new Color(0.17f, 0.14f, 0.12f, 0.97f);
    public static readonly Color AccentGold = new Color(0.85f, 0.67f, 0.36f, 1.00f);
    public static readonly Color AccentCyan = new Color(0.76f, 0.64f, 0.48f, 1.00f);
    public static readonly Color AccentGreen = new Color(0.42f, 0.62f, 0.41f, 1.00f);
    public static readonly Color AccentRed = new Color(0.74f, 0.27f, 0.22f, 1.00f);
    public static readonly Color TextLight = new Color(0.95f, 0.91f, 0.84f, 1.00f);
    public static readonly Color TextMuted = new Color(0.68f, 0.62f, 0.54f, 1.00f);

    private static readonly Color BrassBorder = new Color(0.64f, 0.50f, 0.29f, 0.85f);
    private static readonly Color HeaderBrick = new Color(0.24f, 0.14f, 0.12f, 0.98f);

    public static void Init()
    {
        if (whiteTex == null)
        {
            whiteTex = new Texture2D(1, 1);
            whiteTex.SetPixel(0, 0, Color.white);
            whiteTex.Apply();
        }
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 17;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleLeft;
        titleStyle.normal.textColor = AccentGold;

        subStyle = new GUIStyle(GUI.skin.label);
        subStyle.fontSize = 13;
        subStyle.fontStyle = FontStyle.Bold;
        subStyle.alignment = TextAnchor.MiddleLeft;
        subStyle.normal.textColor = AccentCyan;

        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.fontSize = 14;
        bodyStyle.wordWrap = true;
        bodyStyle.richText = true;
        bodyStyle.alignment = TextAnchor.UpperLeft;
        bodyStyle.normal.textColor = TextLight;

        badgeStyle = new GUIStyle(GUI.skin.label);
        badgeStyle.fontSize = 13;
        badgeStyle.fontStyle = FontStyle.Bold;
        badgeStyle.alignment = TextAnchor.MiddleCenter;
        badgeStyle.normal.textColor = TextLight;

        btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.fontSize = 14;
        btnStyle.fontStyle = FontStyle.Bold;
        btnStyle.alignment = TextAnchor.MiddleCenter;
        btnStyle.normal.textColor = new Color(0.10f, 0.08f, 0.06f, 1f);
        btnStyle.hover.textColor = new Color(0.06f, 0.04f, 0.03f, 1f);
        btnStyle.active.textColor = Color.black;
        btnStyle.normal.background = whiteTex;
        btnStyle.hover.background = whiteTex;
        btnStyle.active.background = whiteTex;

        btnAltStyle = new GUIStyle(btnStyle);
        btnAltStyle.normal.textColor = TextLight;
        btnAltStyle.hover.textColor = AccentGold;
    }

    public static void FillRect(Rect r, Color col)
    {
        Init();
        Color prev = GUI.color;
        GUI.color = col;
        GUI.DrawTexture(r, whiteTex);
        GUI.color = prev;
    }

    public static void DrawOutline(Rect r, float thickness, Color col)
    {
        FillRect(new Rect(r.x, r.y, r.width, thickness), col);
        FillRect(new Rect(r.x, r.yMax - thickness, r.width, thickness), col);
        FillRect(new Rect(r.x, r.y, thickness, r.height), col);
        FillRect(new Rect(r.xMax - thickness, r.y, thickness, r.height), col);
    }

    public static void DrawPanel(Rect r, string header, Color accent)
    {
        Init();
        FillRect(new Rect(r.x + 5f, r.y + 6f, r.width, r.height), new Color(0.03f, 0.02f, 0.02f, 0.55f));
        FillRect(r, BgDark);

        FillRect(new Rect(r.x, r.y, r.width, 38f), HeaderBrick);
        FillRect(new Rect(r.x, r.y + 37f, r.width, 1.5f), BrassBorder);

        DrawOutline(r, 2f, BrassBorder);
        DrawOutline(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), 1f, new Color(0.85f, 0.67f, 0.36f, 0.22f));

        FillRect(new Rect(r.x + 10f, r.y + 13f, 6f, 12f), accent);
        titleStyle.normal.textColor = TextLight;
        GUI.Label(new Rect(r.x + 24f, r.y + 4f, r.width - 36f, 30f), header, titleStyle);
    }

    public static void DrawHintPill(string text, Color accent)
    {
        Init();
        float w = 360f;
        float h = 40f;
        Rect r = new Rect((UITheme.Width - w) * 0.5f, UITheme.Height - 82f, w, h);
        FillRect(new Rect(r.x + 3f, r.y + 4f, r.width, r.height), new Color(0f, 0f, 0f, 0.5f));
        FillRect(r, BgDark);
        DrawOutline(r, 1.5f, BrassBorder);
        FillRect(new Rect(r.x, r.y, 6f, r.height), accent);
        badgeStyle.normal.textColor = TextLight;
        GUI.Label(r, text, badgeStyle);
    }

    public static float DrawSlider(Rect r, string label, float val, Color fillCol)
    {
        Init();
        val = Mathf.Clamp01(val);
        LabelSub(new Rect(r.x, r.y, r.width - 60f, 20f), label, TextLight);
        LabelSub(new Rect(r.xMax - 52f, r.y, 52f, 20f), $"{Mathf.RoundToInt(val * 100f)}%", AccentGold);

        Rect track = new Rect(r.x, r.y + 24f, r.width, 14f);
        FillRect(track, BgCard);
        FillRect(new Rect(track.x + 2f, track.y + 2f, (track.width - 4f) * val, track.height - 4f), fillCol);
        DrawOutline(track, 1f, BrassBorder);

        float knobX = track.x + (track.width - 10f) * val;
        FillRect(new Rect(knobX, track.y - 2f, 10f, track.height + 4f), AccentGold);

        Event e = Event.current;
        Rect hitArea = new Rect(track.x - 6f, track.y - 6f, track.width + 12f, track.height + 12f);
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && hitArea.Contains(e.mousePosition))
        {
            val = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width);
            e.Use();
        }
        return val;
    }

    public static void LabelTitle(Rect r, string text, Color col)
    {
        Init();
        titleStyle.normal.textColor = col;
        GUI.Label(r, text, titleStyle);
    }

    public static void LabelSub(Rect r, string text, Color col)
    {
        Init();
        subStyle.normal.textColor = col;
        GUI.Label(r, text, subStyle);
    }

    public static void LabelBody(Rect r, string text)
    {
        Init();
        GUI.Label(r, text, bodyStyle);
    }

    public static void LabelCentered(Rect r, string text, Color col)
    {
        Init();
        badgeStyle.normal.textColor = col;
        GUI.Label(r, text, badgeStyle);
    }

    public static bool PrimaryButton(Rect r, string text, Color accent)
    {
        Init();
        bool hover = r.Contains(Event.current.mousePosition);
        Color prev = GUI.backgroundColor;
        Color warmBase = Color.Lerp(accent, AccentGold, 0.25f);
        GUI.backgroundColor = hover ? Color.Lerp(warmBase, Color.white, 0.18f) : warmBase;
        bool clicked = GUI.Button(r, text, btnStyle);
        GUI.backgroundColor = prev;
        DrawOutline(r, 1f, new Color(0.18f, 0.12f, 0.07f, 0.7f));
        return clicked;
    }

    public static bool SecondaryButton(Rect r, string text)
    {
        Init();
        bool hover = r.Contains(Event.current.mousePosition);
        Color prev = GUI.backgroundColor;
        GUI.backgroundColor = hover ? new Color(0.28f, 0.22f, 0.18f, 1f) : new Color(0.19f, 0.15f, 0.13f, 1f);
        bool clicked = GUI.Button(r, text, btnAltStyle);
        GUI.backgroundColor = prev;
        DrawOutline(r, 1f, hover ? AccentGold : BrassBorder);
        return clicked;
    }
}
