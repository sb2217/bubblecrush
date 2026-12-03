using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class SpaceArt {
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    public static Sprite Load(string path) {
        if (Cache.TryGetValue(path, out Sprite cached)) return cached;
        Texture2D texture = Resources.Load<Texture2D>("SpaceMatch/" + path);
        Sprite sprite = texture == null ? null : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        Cache[path] = sprite;
        return sprite;
    }
}

public sealed class SpaceMatchEffects : MonoBehaviour {
    public static readonly Color Cyan = new Color(0.45f, 0.95f, 1f);
    public static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
    private static readonly Color[] SparkColors = {
        new Color(0.72f, 0.43f, 1f), new Color(0.45f, 0.95f, 1f), new Color(1f, 0.55f, 0.22f),
        new Color(1f, 0.85f, 0.35f), new Color(1f, 0.35f, 0.30f), new Color(0.55f, 1f, 0.35f)
    };

    public bool SoundOn = true;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private AudioSource source;
    private Font font;

    public void Setup(Font textFont) {
        font = textFont;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        foreach (string name in new[] { "Button", "Select", "Swap", "Invalid", "Match", "Cascade", "Win", "Lose" }) {
            AudioClip clip = Resources.Load<AudioClip>("SpaceMatch/Audio/" + name);
            if (clip != null) clips[name] = clip;
        }
    }

    public void Play(string name) {
        if (SoundOn && clips.TryGetValue(name, out AudioClip clip)) source.PlayOneShot(clip, 0.75f);
    }

    public IEnumerator Slide(RectTransform a, RectTransform b) {
        Vector2 startA = a.anchoredPosition;
        Vector2 startB = b.anchoredPosition;
        float time = 0f;
        while (time < 0.16f) {
            time += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / 0.16f);
            a.anchoredPosition = Vector2.Lerp(startA, startB, t);
            b.anchoredPosition = Vector2.Lerp(startB, startA, t);
            yield return null;
        }
        a.anchoredPosition = startB;
        b.anchoredPosition = startA;
    }

    public IEnumerator Nudge(RectTransform a, RectTransform b) {
        Vector2 startA = a.anchoredPosition;
        Vector2 startB = b.anchoredPosition;
        float time = 0f;
        while (time < 0.22f) {
            time += Time.unscaledDeltaTime;
            float swing = Mathf.Sin(time / 0.22f * Mathf.PI * 2f) * (1f - time / 0.22f) * 14f;
            a.anchoredPosition = startA + new Vector2(swing, 0f);
            b.anchoredPosition = startB - new Vector2(swing, 0f);
            yield return null;
        }
        a.anchoredPosition = startA;
        b.anchoredPosition = startB;
    }

    public void MatchBurst(RectTransform grid, SpaceMatchTile[,] tiles, Match3Board board, HashSet<BoardCell> matches, int gained, int combo) {
        Vector2 centre = Vector2.zero;
        foreach (BoardCell cell in matches) centre += tiles[cell.X, cell.Y].Rect.anchoredPosition;
        centre /= matches.Count;
        foreach (BoardCell cell in matches) {
            SpaceMatchTile tile = tiles[cell.X, cell.Y];
            tile.Character.StartCoroutine(PopRoutine(tile.Character));
            Burst(grid, tile.Rect.anchoredPosition, SparkColors[board.Values[cell.X, cell.Y] % SparkColors.Length]);
        }
        string word = combo > 1 ? ComboWord(combo) + "  " : "";
        Float(grid, centre, word + "+" + gained, combo > 1 ? Gold : Color.white, combo > 1 ? 54 : 42);
        Play(combo > 1 ? "Cascade" : "Match");
        if (combo >= 3) StartCoroutine(Shake(grid));
    }

    private IEnumerator PopRoutine(Image picture) {
        Transform pictureTransform = picture.transform;
        float time = 0f;
        while (time < 0.18f) {
            time += Time.unscaledDeltaTime;
            float t = time / 0.18f;
            pictureTransform.localScale = Vector3.one * (1f - t);
            picture.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        pictureTransform.localScale = Vector3.one;
        picture.color = Color.white;
    }

    private void Burst(RectTransform parent, Vector2 position, Color color) {
        for (int i = 0; i < 3; i++) {
            GameObject sparkObject = new GameObject("Spark", typeof(RectTransform), typeof(Image));
            sparkObject.transform.SetParent(parent, false);
            RectTransform spark = sparkObject.GetComponent<RectTransform>();
            spark.sizeDelta = new Vector2(26f, 26f);
            spark.anchoredPosition = position + Random.insideUnitCircle * 34f;
            Image image = sparkObject.GetComponent<Image>();
            image.sprite = SpaceArt.Load("UI/Star");
            image.color = color;
            image.raycastTarget = false;
            image.StartCoroutine(BurstRoutine(spark, image, color));
        }
    }

    private IEnumerator BurstRoutine(RectTransform spark, Image image, Color color) {
        float time = 0f;
        while (time < 0.35f) {
            time += Time.unscaledDeltaTime;
            float t = time / 0.35f;
            spark.localScale = Vector3.one * (1f + t * 0.8f);
            image.color = new Color(color.r, color.g, color.b, 1f - t);
            yield return null;
        }
        Destroy(spark.gameObject);
    }

    public void Float(RectTransform parent, Vector2 position, string text, Color color, int size) {
        GameObject labelObject = new GameObject("Floating Text", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(parent, false);
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(600f, 100f);
        rect.anchoredPosition = position;
        Text label = labelObject.GetComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        label.text = text;
        Outline outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.02f, 0.03f, 0.10f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);
        label.StartCoroutine(FloatRoutine(rect, label));
    }

    private IEnumerator FloatRoutine(RectTransform rect, Text label) {
        Vector2 start = rect.anchoredPosition;
        float time = 0f;
        while (time < 0.8f) {
            time += Time.unscaledDeltaTime;
            float t = time / 0.8f;
            rect.anchoredPosition = start + Vector2.up * 100f * t;
            Color color = label.color;
            color.a = 1f - Mathf.Clamp01((t - 0.5f) * 2f);
            label.color = color;
            yield return null;
        }
        Destroy(rect.gameObject);
    }

    private IEnumerator Shake(RectTransform board) {
        Vector2 start = board.anchoredPosition;
        float time = 0f;
        while (time < 0.25f) {
            time += Time.unscaledDeltaTime;
            board.anchoredPosition = start + Random.insideUnitCircle * (12f * (1f - time / 0.25f));
            yield return null;
        }
        board.anchoredPosition = start;
    }

    public void PopStars(Transform stars) { StartCoroutine(PopStarsRoutine(stars)); }

    private IEnumerator PopStarsRoutine(Transform stars) {
        int count = stars.childCount;
        for (int i = 0; i < count; i++) stars.GetChild(i).localScale = Vector3.zero;
        float time = 0f;
        while (time < 0.6f) {
            time += Time.unscaledDeltaTime;
            for (int i = 0; i < count; i++) {
                float t = Mathf.Clamp01((time - i * 0.12f) / 0.25f);
                stars.GetChild(i).localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, t) * (1.3f - 0.3f * t);
            }
            yield return null;
        }
        for (int i = 0; i < count; i++) stars.GetChild(i).localScale = Vector3.one;
    }

    private static string ComboWord(int combo) => combo >= 4 ? "COSMIC!" : combo == 3 ? "GREAT!" : "NICE!";
}
