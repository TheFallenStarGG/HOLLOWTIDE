using UnityEngine;

public static class BookAudio
{
    static AudioSource src;

    static void Shot(string key, float vol)
    {
        if (src == null)
        {
            var go = new GameObject("BookAudio");
            UnityEngine.Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
        }
        src.PlayOneShot(ProcAudio.Get(key), vol);
    }

    public static void Flip() { Shot("book_flip", 0.8f); }

    public static void Open() { Shot("book_open", 0.9f); }

    public static void Close() { Shot("book_close", 0.9f); }

    public static void Paper() { Shot("book_paper", 0.8f); }

    public static void Tap() { Shot("book_tap", 0.5f); }
}
