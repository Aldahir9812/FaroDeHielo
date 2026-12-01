using UnityEngine;

public sealed partial class FaroGame
{
    private static readonly Color Ink = new Color32(12, 22, 43, 255);
    private static readonly Color Ice = new Color32(160, 230, 246, 255);
    private static readonly Color Gold = new Color32(255, 213, 113, 255);
    private static readonly Color Pink = new Color32(255, 126, 159, 255);
    private static readonly Color White = new Color32(239, 249, 255, 255);
    private Camera viewCamera;
    private Sprite square;
    private AudioSource audioSource;
    private GUIStyle label;
    private GUIStyle button;
    private Rect frame = new(0, 0, 1, 1);

    private void SetUpArt()
    {
        viewCamera = Camera.main;
        viewCamera.orthographic = true;
        viewCamera.orthographicSize = 5;
        viewCamera.clearFlags = CameraClearFlags.SolidColor;
        viewCamera.backgroundColor = Ink;
        sceneArt = new GameObject("Arte del arrecife").transform;
        sceneArt.SetParent(transform);
        square = Paint(1, (_, _) => Color.white);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        Place("Canal exterior", square, new Vector2(0, -0.25f), new Vector2(17.6f, 8.4f),
            new Color32(54, 106, 154, 255), 0);
        Place("Hielo", square, new Vector2(0, -0.19f), new Vector2(17.34f, 8.17f),
            new Color32(29, 65, 105, 255), 1);
        System.Random snow = new(762);
        for (int i = 0; i < 150; i++)
        {
            float x = (float)snow.NextDouble() * 17.1f - 8.55f;
            float y = (float)snow.NextDouble() * 7.9f - 4.1f;
            float length = 0.05f + (float)snow.NextDouble() * 0.25f;
            Transform streak = Place("Escarcha", square, new Vector2(x, y), new Vector2(length, 0.026f),
                i % 6 == 0 ? new Color32(107, 174, 206, 255) : new Color32(49, 95, 136, 255), 2);
            streak.Rotate(0, 0, i % 2 == 0 ? 26 : -17);
        }

        Sprite rings = Paint(64, (x, y) =>
        {
            float radius = new Vector2(x - 31.5f, y - 31.5f).magnitude;
            if (radius > 30.5f) return Color.clear;
            if (radius > 28.9f) return new Color(0.48f, 0.87f, 0.96f, 0.55f);
            return new Color(0.34f, 0.75f, 0.83f, 0.14f);
        });
        Place("Zona de entrega", rings, Beacon, Vector2.one * 2.2f, Color.white, 3);
        Sprite tower = Paint(32, (x, y) =>
        {
            if (y < 5 && x is >= 3 and <= 28) return Ink;
            if (x is >= 8 and <= 23 && y is >= 5 and <= 23)
            {
                if (x is <= 9 or >= 22) return Ink;
                if (y >= 18) return Gold;
                return y is >= 11 and <= 15 ? Pink : White;
            }
            if (y is >= 24 and <= 29 && Mathf.Abs(x - 15.5f) <= (30 - y) * 2) return Ice;
            return Color.clear;
        });
        Place("Torre", tower, Beacon + Vector2.up * 0.16f, new Vector2(1.04f, 1.2f), Color.white, 4);
        Sprite glow = Paint(32, (x, y) =>
        {
            float radius = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
            return new Color(1, 0.76f, 0.29f, 0.37f * Mathf.Clamp01(1 - radius));
        });
        lamp = Place("Luz", glow, Beacon + Vector2.up * 0.38f, Vector2.one * 1.9f, Color.white, 5);

        Sprite explorer = Paint(32, (x, y) =>
        {
            float radius = new Vector2(x - 15.5f, y - 16).magnitude;
            if (y is >= 3 and <= 8 && x is >= 7 and <= 24) return Ink;
            if (radius > 12.5f) return Color.clear;
            if (radius > 10.6f) return Ink;
            if (y is >= 15 and <= 21 && x is >= 13 and <= 24) return Ink;
            if (y == 19 && x is >= 17 and <= 22) return White;
            if (y is >= 10 and <= 12) return Pink;
            return y >= 21 ? Gold : new Color32(233, 153, 69, 255);
        });
        player = Place("Exploradora", explorer, Vector2.zero, Vector2.one * 0.85f, Color.white, 8);
        batterySprite = Paint(32, (x, y) =>
        {
            if (x is < 5 or > 26 || y < 3 || y > 28) return Color.clear;
            if (y > 24 && (x is < 11 or > 20)) return Color.clear;
            if (x is <= 7 or >= 24 || y <= 5) return Ink;
            if ((y >= 13 && x >= 15 && x + y <= 38) || (y < 15 && x <= 17 && x + y >= 24)) return Ink;
            return y < 10 ? new Color32(75, 190, 172, 255) : new Color32(142, 252, 204, 255);
        });
        stormSprite = Paint(48, (x, y) =>
        {
            Vector2 offset = new(x - 23.5f, y - 23.5f);
            float radius = offset.magnitude;
            if (radius > 23) return Color.clear;
            float arm = Mathf.Sin(Mathf.Atan2(offset.y, offset.x) * 3 + radius * 0.5f);
            if (radius < 4) return White;
            if (arm > 0.52f) return radius < 14 ? Pink : new Color32(187, 145, 249, 255);
            return new Color(0.36f, 0.17f, 0.51f, 0.58f * (1 - radius / 24));
        });
        FitCamera();
    }

    private static Sprite Paint(int size, System.Func<int, int, Color> color)
    {
        Texture2D texture = new(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = color(x, y);
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private Transform Place(string title, Sprite sprite, Vector2 location, Vector2 size, Color color, int order)
    {
        Transform holder = new GameObject(title).transform;
        holder.SetParent(sceneArt);
        holder.position = location;
        Transform graphic = new GameObject("Sprite").transform;
        graphic.SetParent(holder, false);
        graphic.localScale = new Vector3(size.x, size.y, 1);
        SpriteRenderer renderer = graphic.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        return holder;
    }

    private void FitCamera()
    {
        float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
        float width = Mathf.Min(1, (16f / 9f) / aspect);
        float height = Mathf.Min(1, aspect / (16f / 9f));
        frame = new Rect((1 - width) / 2, (1 - height) / 2, width, height);
        viewCamera.rect = frame;
    }

    private void PlaySound(float pitch, float duration, float glide)
    {
        const int Rate = 22050;
        int samples = Mathf.CeilToInt(duration * Rate);
        float[] wave = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)Rate;
            float angle = 2 * Mathf.PI * (pitch * t + glide * t * t / (2 * duration));
            float envelope = Mathf.Min(1, t * 195) * Mathf.Pow(1 - t / duration, 2);
            wave[i] = (Mathf.Sin(angle) + 0.26f * Mathf.Sin(2 * angle)) * 0.20f * envelope;
        }
        AudioClip clip = AudioClip.Create("Tono del faro", samples, 1, Rate, false);
        clip.SetData(wave, 0);
        audioSource.PlayOneShot(clip);
        Destroy(clip, duration + 0.15f);
    }

    private void OnGUI()
    {
        label ??= new GUIStyle(GUI.skin.label);
        button ??= new GUIStyle(GUI.skin.button) { fontSize = 23, fontStyle = FontStyle.Bold };
        Matrix4x4 original = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(frame.x * Screen.width, frame.y * Screen.height, 0),
            Quaternion.identity, new Vector3(frame.width * Screen.width / 1280, frame.height * Screen.height / 720, 1));

        Box(0, 0, 1280, 62, Ink);
        Text("FARO DE HIELO", 22, 8, 265, 42, 25, Ice, true);
        Text("LUZ", 308, 7, 54, 24, 14, Ice, true);
        Box(310, 34, 240, 8, new Color32(51, 70, 103, 255));
        Box(310, 34, 240 * charge / MaxCharge, 8, charge <= 8 ? Pink : Gold);
        Text(Mathf.CeilToInt(charge) + " s", 563, 10, 95, 42, 23, White, true);
        Text("ENTREGAS  " + Mathf.Min(Target, delivered) + "/" + Target, 678, 12, 220, 38, 20, Ice, true);
        Text("MOCHILA  " + carrying + "/2", 891, 12, 190, 38, 20, Ice, true);
        Text(cooldown <= 0 ? "IMPULSO LISTO" : "RECARGANDO", 1092, 12, 177, 38, 16,
            cooldown <= 0 ? Gold : Ice, true);

        Box(0, 669, 1280, 51, Ink);
        Text("WASD / FLECHAS   Mover      ESPACIO   Impulso      ESC   Pausa", 24, 677, 850, 32, 19, Ice);
        if (phase == Phase.Playing && elapsed < noticeEnds)
        {
            Box(427, 609, 426, 39, new Color(0.047f, 0.086f, 0.169f, 0.94f));
            Text(notice, 427, 609, 426, 39, 20, Gold, true, TextAnchor.MiddleCenter);
        }
        if (phase != Phase.Playing) DrawOverlay();
        GUI.matrix = original;
    }

    private void DrawOverlay()
    {
        Box(0, 62, 1280, 607, new Color(0.043f, 0.078f, 0.15f, 0.65f));
        Box(353, 173, 574, 374, Ink);
        Box(353, 173, 574, 4, phase == Phase.Lost ? Pink : Gold);
        string title = phase switch
        {
            Phase.Won => "¡Faro encendido!",
            Phase.Lost => "El faro se apagó",
            Phase.Paused => "Pausa",
            _ => "Faro de Hielo"
        };
        string message = phase switch
        {
            Phase.Won => "Entregaste las 8 baterías en " + Mathf.RoundToInt(elapsed) + " segundos.",
            Phase.Lost => "Entregaste " + delivered + " de " + Target + " baterías.",
            Phase.Paused => "La tormenta espera.",
            _ => "Recoge 8 baterías y llévalas al faro antes de que se apague."
        };
        Text(title, 374, 220, 532, 80, 55, White, true, TextAnchor.MiddleCenter);
        Text(message, 376, 306, 528, 43, 20, Ice, false, TextAnchor.MiddleCenter);
        if (phase == Phase.Menu)
            Text("El impulso te permite atravesar los remolinos.", 379, 352, 522, 37, 19, Ice,
                false, TextAnchor.MiddleCenter);
        string action = phase == Phase.Menu ? "Jugar" : phase == Phase.Paused ? "Continuar" : "Volver a jugar";
        Color original = GUI.backgroundColor;
        GUI.backgroundColor = Gold;
        if (GUI.Button(new Rect(475, 422, 330, 60), action + "  ↵", button))
        {
            if (phase == Phase.Paused) phase = Phase.Playing;
            else BeginRun();
        }
        GUI.backgroundColor = original;
    }

    private void Text(string value, float x, float y, float width, float height, int size, Color color,
        bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = alignment;
        label.normal.textColor = color;
        GUI.Label(new Rect(x, y, width, height), value, label);
    }

    private static void Box(float x, float y, float width, float height, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
