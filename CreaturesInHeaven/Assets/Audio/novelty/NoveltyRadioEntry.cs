
using System;
using System.Globalization;
using System.Linq;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

// append
// replace

public class NoveltyRadioEntry : UdonSharpBehaviour
{
    public AudioClip clip;
    public string[] cueText;
    public string[] cueTitle;
    public Color[] cueTitleColor;
    public float[] cueStart;
    public float[] cueDuration;

    Color _HexToColor(string hex)
    {
        if (!(hex.Length == 6 || hex.Length == 7))
            return Color.white;

        if (hex.StartsWith("#"))
            hex = hex.Substring(1);

        float r = (_HexCharToInt(hex[0]) * 16 + _HexCharToInt(hex[1])) / 255f;
        float g = (_HexCharToInt(hex[2]) * 16 + _HexCharToInt(hex[3])) / 255f;
        float b = (_HexCharToInt(hex[4]) * 16 + _HexCharToInt(hex[5])) / 255f;

        return new Color(r, g, b);
    }

    int _HexCharToInt(char c)
    {
        if (c >= '0' && c <= '9') return c - '0';
        if (c >= 'a' && c <= 'f') return c - 'a' + 10;
        if (c >= 'A' && c <= 'F') return c - 'A' + 10;
        return 0;
    }

    public void _ParseSRT(string text, string colorText)
    {
        cueText = new string[0];
        cueTitle = new string[0];
        cueStart = new float[0];
        cueDuration = new float[0];
        cueTitleColor = new Color[0];

        if (colorText == null || colorText == "")
            return;

        string[] colorList = colorText.Replace("\r", "").Trim().Split("\n");
        Color[] colors = new Color[colorList.Length];
        string[] colorNames = new string[colorList.Length];
        for (int i = 0; i < colorList.Length; i++)
        {
            colorNames[i] = "";
            colors[i] = Color.white;

            if (!colorList[i].Contains(","))
                continue;

            string[] line = colorList[i].Split(",");
            string name = line[0].Trim();
            string color = line[1].Trim();

            if (!color.StartsWith("#"))
                continue;

            colorNames[i] = name;
            colors[i] = _HexToColor(color);
        }

        if (text == null || text == "")
            return;

        // convert lines that have only whitespace into just \n
        string[] rawLines = text.Replace("\r", "").Split('\n');
        for (int i = 0; i < rawLines.Length; i++)
            rawLines[i] = rawLines[i].Trim();

        text = string.Join("\n", rawLines);

        // each entry in an srt file is separated by 1 empty line
        string[] entries = text.Split("\n\n");
        int idx = 0;

        cueText = new string[entries.Length];
        cueTitle = new string[entries.Length];
        cueStart = new float[entries.Length];
        cueDuration = new float[entries.Length];
        cueTitleColor = new Color[entries.Length];

        for (int i = 0; i < entries.Length; i++)
        {
            string[] lines = entries[i].Trim().Split("\n");
            if (lines.Length < 3) // an entry needs to be at least 3 lines. index, timecode, then N text lines
                continue;

            string timecode = lines[1];
            if (!timecode.Contains(" --> "))
                continue;

            string[] times = timecode.Split(" --> ");

            TimeSpan startTimeSpan;
            string startTimecode = times[0].Trim().Replace('.', ',');
            if (!TimeSpan.TryParseExact(startTimecode, @"hh\:mm\:ss\,fff", CultureInfo.InvariantCulture, out startTimeSpan))
                continue;
            float startTime = (float)startTimeSpan.TotalSeconds;

            TimeSpan endTimeSpan;
            string endTimecode = times[1].Trim().Replace('.', ',');
            if (!TimeSpan.TryParseExact(endTimecode, @"hh\:mm\:ss\,fff", CultureInfo.InvariantCulture, out endTimeSpan))
                continue;
            float endTime = (float)endTimeSpan.TotalSeconds;

            string title = null;
            if (lines[2].StartsWith("#["))
            {
                int start = lines[2].IndexOf("[");
                int end = lines[2].IndexOf("]");
                if (start != -1 && end != -1 && end > start)
                {
                    title = lines[2].Substring(start + 1, end - start - 1);
                    lines[2] = lines[2].Substring(end + 1).TrimStart();
                }
            }

            string line = string.Join("\n", lines, 2, lines.Length - 2).Trim();

            cueText[idx] = line;
            cueTitle[idx] = title;
            cueStart[idx] = startTime;
            cueDuration[idx] = endTime - startTime;

            if (colorText.Length > 0)
            {
                bool found = false;
                for (int j = 0; j < colorNames.Length; j++) // search to see if this color is already used
                {
                    if (title == colorNames[j])
                    {
                        cueTitleColor[idx] = colors[j];
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    cueTitleColor[idx] = Color.white;
                }
            }
            else
            {
                cueTitleColor[idx] = Color.white;
            }

            idx++;
        }

        // resize the arrays
        string[] cueTextTemp = new string[idx];
        Array.Copy(cueText, cueTextTemp, idx);
        cueText = cueTextTemp;

        string[] cueSpeakerTemp = new string[idx];
        Array.Copy(cueTitle, cueSpeakerTemp, idx);
        cueTitle = cueSpeakerTemp;

        float[] cueStartTemp = new float[idx];
        Array.Copy(cueStart, cueStartTemp, idx);
        cueStart = cueStartTemp;

        float[] cueEndTemp = new float[idx];
        Array.Copy(cueDuration, cueEndTemp, idx);
        cueDuration = cueEndTemp;

        Color[] cueTitleColorTemp = new Color[idx];
        Array.Copy(cueTitleColor, cueTitleColorTemp, idx);
        cueTitleColor = cueTitleColorTemp;
    }
}
