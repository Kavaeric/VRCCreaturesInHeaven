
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

    NoveltyRadio radio;

    public void _Initialize(NoveltyRadio radio, NoveltyRadioEntry entry, int i, bool startFaded, bool replace)
    {
        this.radio = radio;

        timerID++;
        if (!startFaded)
            SendCustomEventDelayedSeconds(nameof(_Fade), entry.cueDuration[i]);

        if (!replace)
        {
            title.text = entry.cueTitle[i];
            title.color = entry.cueTitleColor[i];
        }

        text.text = entry.cueText[i];

        text.color = radio.textColor;
        if (startFaded)
            text.color = radio.fadeColor;
    }

    public void _Fade()
    {
        timerID--;

        if(timerID == 0) // all events have been consumed
            text.color = radio.fadeColor;
    }
}
