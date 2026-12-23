using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public static class EndCard
{
    struct Line
    {
        public string Text;
        public int Size;
        public FontRole Role;
        public float Y, Before, Fade;
        public bool Accent;
    }

    public static IEnumerator Play(Transform parent)
    {
        var go = new GameObject("EndCard");
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var group = go.AddComponent<CanvasGroup>();

        var back = UiKit.Stretch("Back", go.transform);
        UiKit.Img(back, UiKit.White, Color.black, false, true);

        var lines = new[]
        {
            new Line { Text = "THANK YOU FOR PLAYING THE HOLLOWTIDE DEMO.", Size = 54, Role = FontRole.Title, Y = 260f, Before = 0f, Fade = 1.6f },
            new Line { Text = "You came to Gull's End to restore the light.", Size = 40, Role = FontRole.Italic, Y = 110f, Before = 2.4f, Fade = 1.4f },
            new Line { Text = "You may have awakened something else.", Size = 40, Role = FontRole.Italic, Y = 20f, Before = 2.6f, Fade = 2f },
            new Line { Text = "YOUR STORY IS NOT OVER.", Size = 62, Role = FontRole.Title, Y = -130f, Before = 3f, Fade = 0.5f, Accent = true },
            new Line { Text = "HOLLOWTIDE - FULL GAME COMING SOON.", Size = 32, Role = FontRole.Ui, Y = -290f, Before = 2.8f, Fade = 1.4f },
            new Line { Text = "This demo was only a limited portion of the full game.", Size = 28, Role = FontRole.Italic, Y = -350f, Before = 0.6f, Fade = 1.2f }
        };

        var texts = new Text[lines.Length];
        var mid = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < lines.Length; i++)
        {
            var l = lines[i];
            texts[i] = UiKit.Txt(go.transform, "Line" + i, l.Text, l.Size, TextAnchor.MiddleCenter, mid, new Vector2(0f, l.Y), new Vector2(1800f, 100f), false, false, l.Role);
            Color c = l.Accent ? UiKit.Ember : UiKit.Bone;
            c.a = 0f;
            texts[i].color = c;
        }

        yield return new WaitForSecondsRealtime(3f);

        for (int i = 0; i < lines.Length; i++)
        {
            yield return new WaitForSecondsRealtime(lines[i].Before);
            if (lines[i].Accent) AudioDirector.Play2D("bell", 0.8f, 0.6f);
            Color c = texts[i].color;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / lines[i].Fade)
            {
                c.a = Mathf.SmoothStep(0f, 1f, t);
                texts[i].color = c;
                yield return null;
            }
            c.a = 1f;
            texts[i].color = c;
        }

        yield return new WaitForSecondsRealtime(6f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 2f)
        {
            for (int i = 0; i < texts.Length; i++)
            {
                Color c = texts[i].color;
                c.a = 1f - t;
                texts[i].color = c;
            }
            yield return null;
        }
        group.alpha = 1f;
        for (int i = 0; i < texts.Length; i++) texts[i].enabled = false;
    }
}
