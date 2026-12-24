
using Cysharp.Threading.Tasks.Triggers;
using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
public class NoveltyRadio : UdonSharpBehaviour
{
    // config
    [Header("Config")]
    public Color TextColor = Color.white;
    public Color FadeColor = Color.gray;
    public AudioClip[] clips;
    public TextAsset[] subtitles;
    public TextAsset colors;
    public AudioClip startOneshot;
    public AudioClip stopOneshot;
    public float oneShotVolume = 0.5f;
    public int maxSubtitleLinesOnScreen = 8; // max number of subtitle lines on screen at a time.
    //public float showSubtitlesRange = 5; // how close the player needs to be to see subtitles
    public float subtitleHoldTime = 10; // how long to hold subtitles after the clip stops.
    public AudioSource audioSource;
    public AudioSource audioSourceMisc;
    public AudioSource tapeNoiseAudioSource;

    public GameObject noveltyRadioEntryPrefab;
    public GameObject subtitlesRootObject;
    public Transform subtitlesLinesParent;
    public GameObject subtitlesLinePrefab;


    //public string[] planeNames;
    //public Color[] planeColors;

    // internal
    [Header("Internal")]
    public NoveltyRadioEntry[] entries;
    public bool prevAudioSourcePlaying;

    [Header("Synced Internal")]
    public int[] order;
    public int currentIndex;
    public float currentTime;
    public int currentSubtitleIndex;
    public bool playing;

    // when player joins, give them the current state, including how the list was shuffled.
    public override void OnPlayerRestored(VRCPlayerApi player)
    {
        _Log("OnPlayerRestored");
        if (Networking.IsOwner(this.gameObject) && player != Networking.LocalPlayer)
        {
            NetworkCalling.SendCustomNetworkEvent(this, VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(SetupLateJoiner), player.playerId, order, currentIndex, currentTime, playing);
        }
    }

    [NetworkCallable]
    public void SetupLateJoiner(int player, int[] Order, int CurrentEntry, float CurrentTime, bool playing)
    {
        _Log("SetupLateJoiner");
        if (Networking.LocalPlayer.playerId != player)
            return;

        this.order = Order;
        this.currentIndex = CurrentEntry;
        this.currentTime = CurrentTime;
        this.playing = playing;
        if (playing)
        {
            StartPlaying(CurrentEntry, CurrentTime);
        }
    }

    [NetworkCallable]
    public void StartPlaying(int index, float time)
    {
        _Log("StartPlaying");

        playing = true;
        currentIndex = index;
        currentTime = time;
        audioSource.time = time;
        tapeNoiseAudioSource.gameObject.SetActive(true);
        currentSubtitleIndex = 0;
        _ClearSubtitles();

        if (entries.Length == 0) // if there are no entries, playoneshot on the main audio source so the finish detection in Update() fires.
        {
            audioSource.PlayOneShot(startOneshot, oneShotVolume);
            return;
        }
        audioSourceMisc.PlayOneShot(startOneshot, oneShotVolume);
        audioSource.clip = entries[order[index]].clip;
        audioSource.Play();
        audioSource.time = time;

        if (time > 0) // we're starting in the middle, so we need to force the subtitle state
        {
            //_ForceSubtitleState();
        }
    }

    public void _Log(string message)
    {
        Debug.Log("Novelty Radio: " + message);
    }

    //public void _ForceSubtitleState()
    //{
    //    _ClearSubtitles();
    //
    //    NoveltyRadioEntry currentEntry = entries[order[currentIndex]];
    //    for (int i = 0; i < currentEntry.cueText.Length; i++)
    //    {
    //        // if we caught up
    //        if (currentEntry.cueStart[i] >= currentTime)
    //            break;
    //
    //        bool faded = currentEntry.cueStart[i] + currentEntry.cueDuration[i] >= currentTime;
    //
    //        _AddLine(currentEntry, currentSubtitleIndex, true);
    //
    //        currentSubtitleIndex = i;
    //    }
    //}

    NoveltyRadioSubtitleLine line;
    public void _AddLine(NoveltyRadioEntry entry, int i, bool startFaded)
    {
        _Log("_AddLine");
        bool replace = entry.cueTitle[i] == "=";

        if (!replace || line == null)
        {
            GameObject newLine = Instantiate(subtitlesLinePrefab);
            newLine.transform.SetParent(subtitlesLinesParent, false);
            line = newLine.GetComponent<NoveltyRadioSubtitleLine>();
        }

        line._Initialize(this, entry, i, startFaded, replace);

        // If we have more lines than max, destroy an old one.
        if (subtitlesLinesParent.childCount > maxSubtitleLinesOnScreen && subtitlesLinesParent.childCount > 0)
        {
            Destroy(subtitlesLinesParent.GetChild(0).gameObject);
        }
    }

    public void _ClearSubtitles()
    {
        NoveltyRadioSubtitleLine[] lines = subtitlesLinesParent.GetComponentsInChildren<NoveltyRadioSubtitleLine>();
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            Destroy(lines[i].gameObject);
        }
    }


    [NetworkCallable]
    public void StopPlaying()
    {
        _Log("StopPlaying");
        playing = false;
        audioSource.Stop();
        prevAudioSourcePlaying = false;
        audioSourceMisc.PlayOneShot(stopOneshot, oneShotVolume);
        tapeNoiseAudioSource.gameObject.SetActive(false);
        stoppedPlayingDelay = subtitleHoldTime;
    }

    void Start()
    {
        _Log("Start");

        // Find subtitles that match by name
        entries = new NoveltyRadioEntry[clips.Length];
        int idx = 0;
        for (int i = 0; i < clips.Length; i++)
        {
            // search for a subtitle that matches the name and parse it
            // n^2 slow but only runs in start() so it's fine
            //bool found = false;
            for (int j = 0; j < subtitles.Length; j++)
            {
                string name0 = clips[i].name.ToLower();
                string name1 = subtitles[j].name.ToLower();

                if (name0.Contains(".")) name0 = name0.Split(".")[0];
                if (name1.Contains(".")) name1 = name1.Split(".")[0];

                if (name0 == name1) // found!
                {
                    GameObject entryObject = Instantiate(noveltyRadioEntryPrefab, this.transform);
                    NoveltyRadioEntry entry = entryObject.GetComponent<NoveltyRadioEntry>();
                    entry.clip = clips[i];
                    entries[idx] = entry;
                    entry._ParseSRT(subtitles[j].text, colors.text);
                    //found = true;
                    idx++;

                    break;
                }
            }

            //if (!found)
            //{
            //    _Log(entry.name + " is missing subtitles");
            //}
        }

        NoveltyRadioEntry[] entriesTemp = new NoveltyRadioEntry[idx];
        Array.Copy(entries, entriesTemp, idx);
        entries = entriesTemp;

        order = new int[entries.Length];

        // shuffle
        if (Networking.IsOwner(this.gameObject))
        {
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }
            for (int i = 0; i < order.Length; i++)
            {
                int idxRandom = UnityEngine.Random.Range(i, order.Length);
                // swap
                int temp = order[idxRandom];
                order[idxRandom] = order[i];
                order[i] = temp;
            }
        }
    }

    // Only way to (afaik) to 100% guarnatee enter/exit events fire is to do it in Update()
    //bool playerInRange = false;
    //bool prevPlayerInRange = false;
    public void Update()
    {
        //playerInRange = Vector3.Distance(Networking.LocalPlayer.GetPosition(), this.transform.position) < showSubtitlesRange;
        //
        //if (prevPlayerInRange != playerInRange)
        //{
        //    if (playerInRange)
        //        _OnPlayerEntered();
        //    else
        //        _OnPlayerExited();
        //}

        if (audioSource.isPlaying)
            currentTime = audioSource.time;

        if (audioSource.isPlaying != prevAudioSourcePlaying)
        {
            prevAudioSourcePlaying = audioSource.isPlaying;
            if (!audioSource.isPlaying)
            {
                // stopped playing
                StopPlaying();
            }
        }

        subtitlesRootObject.SetActive(playing || stoppedPlayingDelay > 0);
        stoppedPlayingDelay -= Time.deltaTime; // keeps subtitles up for an extra bit after it has stopped.

        if (playing)
        {
            if (entries.Length > 0)
            {
                NoveltyRadioEntry currentEntry = entries[order[currentIndex]];
                if (currentEntry.cueStart.Length > 0 && currentSubtitleIndex < currentEntry.cueStart.Length)
                {
                    // if we caught up
                    if (currentTime >= currentEntry.cueStart[currentSubtitleIndex])
                    {
                        _AddLine(currentEntry, currentSubtitleIndex, false);
                        currentSubtitleIndex++;
                    }
                }
            }
        }
    }

    float stoppedPlayingDelay = 0;
    
    //public void _OnPlayerEntered()
    //{
    //}
    //
    //public void _OnPlayerExited()
    //{
    //}

    public override void Interact()
    {
        _Log("Interact");

        if (!playing)
        {
            if (entries.Length != 0)
            {
                currentIndex++;
                currentIndex %= entries.Length;
            }
            NetworkCalling.SendCustomNetworkEvent(this, VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(StartPlaying), currentIndex, 0.0f);
        }
        else
        {
            NetworkCalling.SendCustomNetworkEvent(this, VRC.Udon.Common.Interfaces.NetworkEventTarget.All, nameof(StopPlaying));
        }
    }
}
