
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class NoveltyRadio : UdonSharpBehaviour
{
    [UdonSynced]
    public int[] Order;



    public AudioClip[] AudioClips;
    public TextAsset[] Subtitles;

    void Start()
    {
        // sort subtitles by name to match the clips and warn for any ones missing
        for (int i = 0; i < AudioClips.Length; i++)
        {

        }

        // pick an order

        // sync
    }
}
