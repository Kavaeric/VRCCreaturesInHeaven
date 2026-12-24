
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;

public class NoveltyRadioSubtitleLine : UdonSharpBehaviour
{
    public Text title;
    public Text text;

    int timerID = 0;

    public void _Initialize(NoveltyRadioEntry entry, int i, bool startFaded, bool replace)
    {
        timerID++;
        if (!startFaded)
            SendCustomEventDelayedSeconds(nameof(_Fade), entry.cueDuration[i]);

        this.title.text = entry.cueTitle[i];
        this.title.color = entry.cueTitleColor[i];

        if (replace)
            this.title.text = "";

        this.text.text = entry.cueText[i];

        this.text.color = new Color(1.0f, 1.0f, 1.0f, 0.5f);
        if (startFaded)
            this.text.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
    }

    public void _Fade()
    {
        timerID--;

        if(timerID == 0) // all events have been consumed
            this.text.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);
    }
}
