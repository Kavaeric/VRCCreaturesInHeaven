using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine.SceneManagement;

// Inspired by the Unreal Engine Reference Viewer.

// Liscence: MIT / CC0
// do whatever you want! no credit needed.

public class ReferenceViewer : EditorWindow
{
    [MenuItem("Tools/Torvid/Reference Viewer #&r")]
    static void Init()
    {
        ReferenceViewer window = (ReferenceViewer)GetWindow(typeof(ReferenceViewer));
        window.titleContent = new GUIContent("Reference Viewer");
        window.Show();
        window.Rescan();
    }

    void OnEnable()
    {
        Rescan();
    }

    void OnSelectionChange()
    {
        Repaint();
    }

    List<ReferenceViewerItem> UsedBy;
    List<ReferenceViewerItem> Uses;
    ReferenceViewerItem Selected;
    bool scanScene = true;

    public void Rescan()
    {
        if (Selection.objects.Length != 1)
            return;
        Selected = new ReferenceViewerItem();
        //Selected.path = AssetDatabase.GetAssetPath(Selection.objects[0]);
        Selected.asset = Selection.objects[0];
        Selected.thumbnail = AssetPreview.GetAssetPreview(Selection.objects[0]) ?? AssetPreview.GetMiniThumbnail(Selection.objects[0]);

        //string[] UsedByPaths;
        //string[] UsesPaths;
        UnityEngine.Object[] UsedBySceneObjects;
        UnityEngine.Object[] UsesSceneObjects;
        Find(Selection.objects[0], scanScene, out UsedBySceneObjects, out UsesSceneObjects); //  out UsedByPaths, out UsesPaths,

        ReferenceViewerItem thing = new ReferenceViewerItem();

        UsedBy = new List<ReferenceViewerItem>();
        Uses = new List<ReferenceViewerItem>();

        //for (int i = 0; i < UsedByPaths.Length; i++)
        //{
        //    ReferenceViewerItem item = new ReferenceViewerItem();
        //    //item.path = UsedByPaths[i];
        //    item.asset = AssetDatabase.LoadAssetAtPath(UsedByPaths[i], typeof(UnityEngine.Object));
        //    item.thumbnail = AssetPreview.GetAssetPreview(item.asset) ?? AssetPreview.GetMiniThumbnail(item.asset);
        //    UsedBy.Add(item);
        //}

        for (int i = 0; i < UsedBySceneObjects.Length; i++)
        {
            ReferenceViewerItem item = new ReferenceViewerItem();
            //item.path = null;
            item.asset = UsedBySceneObjects[i];
            item.thumbnail = AssetPreview.GetAssetPreview(item.asset) ?? AssetPreview.GetMiniThumbnail(item.asset);
            UsedBy.Add(item);
        }

        //for (int i = 0; i < UsesPaths.Length; i++)
        //{
        //    ReferenceViewerItem item = new ReferenceViewerItem();
        //    //item.path = UsesPaths[i];
        //    item.asset = AssetDatabase.LoadAssetAtPath(UsesPaths[i], typeof(UnityEngine.Object));
        //    item.thumbnail = AssetPreview.GetAssetPreview(item.asset) ?? AssetPreview.GetMiniThumbnail(item.asset);
        //    Uses.Add(item);
        //}

        for (int i = 0; i < UsesSceneObjects.Length; i++)
        {
            ReferenceViewerItem item = new ReferenceViewerItem();
            //item.path = null;
            item.asset = UsesSceneObjects[i];
            item.thumbnail = AssetPreview.GetAssetPreview(item.asset) ?? AssetPreview.GetMiniThumbnail(item.asset);
            Uses.Add(item);
        }


        float iconHeight = 64 + EditorGUIUtility.singleLineHeight;
        float UsedByHeight = iconHeight * UsedBy.Count;
        float UsesHeight = iconHeight * Uses.Count;
        float maxHeight = Math.Max(UsedByHeight, Math.Max(UsesHeight, iconHeight));
        scrollPosition = new Vector2(0, maxHeight / 2);
    }

    public class ReferenceViewerItem
    {
        //public string path;
        public Texture2D thumbnail;
        public UnityEngine.Object asset;
    }

    public static Rect GetCombinedBounds(Rect r1, Rect r2)
    {
        float minX = Mathf.Min(r1.xMin, r2.xMin);
        float minY = Mathf.Min(r1.yMin, r2.yMin);
        float maxX = Mathf.Max(r1.xMax, r2.xMax);
        float maxY = Mathf.Max(r1.yMax, r2.yMax);

        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    Rect DrawAssetIcon(ReferenceViewerItem item)
    {
        if (item == null)
            return Rect.zero;

        if (item.asset == null)
            return Rect.zero;

        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            GUIContent content = new GUIContent(item.asset.name);
            float textWidth = EditorStyles.miniLabel.CalcSize(content).x;
            float textHeight = EditorGUIUtility.singleLineHeight;

            float iconSize = 64;
            float totalWidth = Math.Max(textWidth, iconSize);
            float totalHeight = iconSize + textHeight;

            Rect TotalRect = GUILayoutUtility.GetRect(totalWidth, totalHeight, GUILayout.Width(totalWidth));

            float padIcon = (totalWidth - iconSize) / 2;
            float padText = (totalWidth - textWidth) / 2;

            Rect iconRect = new Rect(TotalRect.x + padIcon, TotalRect.y, iconSize, iconSize);
            Rect labelRect = new Rect(TotalRect.x + padText, TotalRect.y + iconSize, textWidth, textHeight);

            GUI.Box(TotalRect, "");

            if (Selection.objects.Length == 1 && Selection.objects[0] == item.asset)
            {
                EditorGUI.DrawRect(TotalRect, new Color(44 / 255f, 93 / 255f, 135 / 255f));
            }
            else
            {
                if (item.asset is GameObject && (item.asset as GameObject).scene.name != null)
                {
                    EditorGUI.DrawRect(TotalRect, new Color(48 / 255.0f, 36 / 255.0f, 36 / 255.0f));
                }
                else
                {
                    EditorGUI.DrawRect(TotalRect, new Color(51 / 255f, 51 / 255f, 51 / 255f));
                }
            }

            GUI.DrawTexture(iconRect, item.thumbnail, ScaleMode.ScaleToFit);
            GUI.Label(labelRect, item.asset.name, EditorStyles.miniLabel);

            if (AssetPreview.IsLoadingAssetPreview(item.asset.GetInstanceID()))
                Repaint();

            Event e = Event.current;
            if (e.type == EventType.MouseDown && TotalRect.Contains(e.mousePosition))
            {
                Selection.objects = new UnityEngine.Object[] { item.asset };
                EditorGUIUtility.PingObject(item.asset);
                Repaint();
            }
            GUILayout.FlexibleSpace();

            return TotalRect;
        }
    }

    void DrawSplineWithArrow(Vector2 start, Vector2 end, Color color)
    {
        // line
        float tangentLength = Mathf.Abs(end.x - start.x) * 0.5f;
        Vector2 startTangent = start + Vector2.right * tangentLength;
        Vector2 endTangent = end + Vector2.left * tangentLength;
        Handles.DrawBezier(start, end, startTangent, endTangent, color, null, 2f);

        // arrow head
        float size = 10;
        Vector2 dir = (end - endTangent).normalized;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        Vector2 a = end;
        Vector2 b = end - dir * size + perp * size * 0.5f;
        Vector2 c = end - dir * size - perp * size * 0.5f;
        Handles.color = color;
        Handles.DrawAAConvexPolygon(a, b, c);
    }

    Vector2 scrollPosition;

    void OnGUI()
    {

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Rescan (first time is slow)"))
            {
                Rescan();
            }
            scanScene = GUILayout.Toggle(scanScene, "Also scan currently open scene");
        }

        if (UsedBy == null)
            return;

        if (Uses == null)
            return;

        float iconHeight = 64 + EditorGUIUtility.singleLineHeight;
        float UsedByHeight = iconHeight * UsedBy.Count;
        float UsesHeight = iconHeight * Uses.Count;
        float maxHeight = Math.Max(UsedByHeight, Math.Max(UsesHeight, iconHeight));

        float padHeight = (maxHeight - iconHeight) / 2;
        float padUsedBy = (maxHeight - UsedByHeight) / 2;
        float padDependancies = (maxHeight - UsesHeight) / 2;

        List<Vector2> Start = new List<Vector2>();
        List<Vector2> End = new List<Vector2>();
        Vector2 CenterLeft = Vector2.zero;
        Vector2 CenterRight = Vector2.zero;

        scrollPosition = GUILayout.BeginScrollView(scrollPosition);
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(true)))
            {
                GUILayout.Space(50);
                GUILayout.Space(padUsedBy);
                for (int i = 0; i < UsedBy.Count; i++)
                {
                    Rect rect = DrawAssetIcon(UsedBy[i]);
                    Start.Add(rect.center + new Vector2(rect.width / 2, 0));
                }
                GUILayout.Space(50);
            }

            GUILayout.Space(200);
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(true)))
            {
                GUILayout.Space(50);
                GUILayout.Space(padHeight);
                Rect rect = DrawAssetIcon(Selected);
                CenterLeft = rect.center + new Vector2(rect.width / 2, 0);
                CenterRight = rect.center - new Vector2(rect.width / 2, 0);
                GUILayout.Space(50);
            }
            GUILayout.Space(200);

            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(true)))
            {
                GUILayout.Space(50);
                GUILayout.Space(padDependancies);
                for (int i = 0; i < Uses.Count; i++)
                {
                    Rect rect = DrawAssetIcon(Uses[i]);
                    End.Add(rect.center - new Vector2(rect.width / 2, 0));
                }
                GUILayout.Space(50);
            }
        }

        GUILayout.EndScrollView();
        for (int i = 0; i < Start.Count; i++)
        {
            DrawSplineWithArrow(Start[i] - scrollPosition, CenterRight - scrollPosition, Color.white);
        }

        for (int i = 0; i < End.Count; i++)
        {
            DrawSplineWithArrow(CenterLeft - scrollPosition, End[i] - scrollPosition, Color.white);
        }
    }

    // Extensions to search
    static HashSet<string> ScanExts = new HashSet<string>(new[]
    {
        ".prefab",".unity",".meta",".mat",".asset",".controller",".overridecontroller",
        ".anim",".playable",".guiskin",".mask",".rendertexture",".psb",".spriteatlas",
        ".asmdef",".uxml",".uss",".shadergraph",".vfx",".timeline",".signal"
    });

    // Boyer-Moore-Horspool string search!
    static int[] BuildRightmostTable(ReadOnlySpan<byte> needle)
    {
        int m = needle.Length;
        var table = new int[256];

        for (int i = 0; i < 256; i++)
        {
            table[i] = m;
        }

        for (int i = 0; i < m - 1; i++)
        {
            table[needle[i]] = m - 1 - i;
        }

        return table;
    }

    static int CheckBMH(ReadOnlySpan<byte> haystack, ReadOnlySpan<byte> needle, int[] skip)
    {
        int m = needle.Length;
        int n = haystack.Length;
        if (m == 0)
            return -1;
        if (m == 1)
            return -1;
        if (m > n)
            return -1;

        int last = m - 1;
        byte lastByte = needle[last];
        int i = 0;

        while (i <= n - m)
        {
            byte b = haystack[i + last];
            if (b == lastByte)
            {
                if (haystack.Slice(i, m).SequenceEqual(needle))
                    return i;
            }
            i += skip[b];
        }
        return -1;
    }

    public static void Find(UnityEngine.Object selected, bool scanScene, out UnityEngine.Object[] SceneUsedBy, out UnityEngine.Object[] SceneUses)// out string[] UsedBy, out string[] Uses, 
    {
        ProfilerMarker Find = new ProfilerMarker(nameof(Find));
        Find.Begin();

        HashSet<UnityEngine.Object> SceneDependancies = new HashSet<UnityEngine.Object>();
        HashSet<UnityEngine.Object> SceneDependants = new HashSet<UnityEngine.Object>();

        string path = AssetDatabase.GetAssetPath(selected);

        var what = AssetDatabase.GetDependencies(path, false);
        for (int i = 0; i < what.Length; i++)
        {
            if (what[i].StartsWith("Assets")) // only check the Assets folder.
            {
                var thing = AssetDatabase.LoadAssetAtPath(what[i], typeof(UnityEngine.Object));
                SceneDependancies.Add(thing);
            }
        }

        string guidText = AssetDatabase.AssetPathToGUID(path);
        byte[] guid = Encoding.ASCII.GetBytes(guidText);
        int[] skip = BuildRightmostTable(guid);

        // find all files
        ProfilerMarker findFiles = new ProfilerMarker(nameof(findFiles));
        findFiles.Begin();
        var files = new List<string>();
        foreach (var root in new[] { "Assets" })//  "Packages", 
        {
            foreach (var p in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
                files.Add(p);
        }

        var allFiles = new ConcurrentBag<(string path, int size)>();
        Parallel.For(0, files.Count, new ParallelOptions { MaxDegreeOfParallelism = 16 }, i =>
        {
            string file = files[i];

            if (!ScanExts.Contains(Path.GetExtension(file).ToLowerInvariant()))
                return;

            var info = new FileInfo(file);
            allFiles.Add((info.FullName, (int)info.Length));
        });

        findFiles.End();

        const int chunkSize = 1024 * 1024 * 8; // 8 MB
        int overlap = guid.Length - 1;

        ProfilerMarker buildChunks = new ProfilerMarker(nameof(buildChunks));
        buildChunks.Begin();
        // Split files into 1 MB chunks, so they can be churned through in parallel better
        var allChunks = new List<(string path, long start, int length)>();
        foreach (var f in allFiles)
        {
            long size = f.size;
            for (long start = 0; start < size; start += chunkSize)
            {
                long nominalEnd = Math.Min(start + chunkSize, size);
                long endWithOverlap = (nominalEnd < size) ? Math.Min(nominalEnd + overlap, size) : nominalEnd;
                int length = (int)(endWithOverlap - start);
                allChunks.Add((f.path, start, length));
            }
        }
        buildChunks.End();

        var hitSet = new ConcurrentDictionary<string, int>();

        int processed = 0;
        int total = allChunks.Count;
        int mainId = Thread.CurrentThread.ManagedThreadId;

        ProfilerMarker indexing = new ProfilerMarker(nameof(indexing));
        indexing.Begin();
        Parallel.For(0, total, new ParallelOptions { MaxDegreeOfParallelism = 16 }, i =>
        {
            var chunk = allChunks[i];
            var file = chunk.path;
            ProfilerMarker scan = new ProfilerMarker(nameof(scan) + ", " + file + "@" + chunk.start);
            scan.Begin();

            // Sleep so we don't lock up the users's sytsem while processing
            if (i % 10 == 0)
                Thread.Sleep(0);

            if (Thread.CurrentThread.ManagedThreadId == mainId)
                EditorUtility.DisplayProgressBar("Scanning for dependents in Project (slow first time)", file, ((float)processed / (total)) * 0.5f);

            byte[] buffer = new byte[chunk.length];
            if (chunk.start == 0 && chunk.length < chunkSize)
            {
                ProfilerMarker readAllBytes = new ProfilerMarker(nameof(readAllBytes));
                readAllBytes.Begin();
                buffer = File.ReadAllBytes(file);
                readAllBytes.End();
            }
            else
            {
                ProfilerMarker createStream = new ProfilerMarker(nameof(createStream));
                createStream.Begin();
                var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, false);
                createStream.End();

                fs.Position = chunk.start;

                ProfilerMarker read = new ProfilerMarker(nameof(read));
                read.Begin();
                int readTotal = 0;
                while (readTotal < chunk.length)
                {
                    int n = fs.Read(buffer, readTotal, chunk.length - readTotal);
                    if (n == 0)
                        break;
                    readTotal += n;
                }
                read.End();
            }

            ProfilerMarker contains = new ProfilerMarker(nameof(contains));
            contains.Begin();
            if (CheckBMH(buffer, guid, skip) != -1)
            {
                hitSet.TryAdd(file, 1);
            }
            contains.End();

            processed++;

            scan.End();
        });

        indexing.End();

        ProfilerMarker FilteringDuplicates = new ProfilerMarker(nameof(FilteringDuplicates));
        FilteringDuplicates.Begin();
        List<string> hits2 = hitSet.Keys.ToList();
        //HashSet<string> foundObjects = new HashSet<string>();
        //HashSet<UnityEngine.Object> foundObjects2 = new HashSet<UnityEngine.Object>();
        for (int i = 0; i < hits2.Count; i++)
        {
            EditorUtility.DisplayProgressBar("Scanning for dependents (slow first time)", hits2[i], Mathf.Lerp(0.0f, 0.5f, (float)i / (hits2.Count)));
            if (hits2[i].EndsWith(".meta"))
                hits2[i] = hits2[i].Substring(0, hits2[i].Length - 5);

            hits2[i] = hits2[i].Replace("\\", "/");

            string path2 = FileUtil.GetProjectRelativePath(hits2[i]);
            if (path == path2)
                continue;
            //foundObjects.Add(path2);
            var asset = AssetDatabase.LoadAssetAtPath(path2, typeof(UnityEngine.Object));
            if (asset == selected)
                continue;
            //foundObjects2.Add(asset);
            SceneDependants.Add(asset);
        }
        //SceneDependants = foundObjects.ToArray();

        EditorUtility.ClearProgressBar();
        FilteringDuplicates.End();

        if (scanScene)
        {
            ProfilerMarker ScanSceneFindDependancies = new ProfilerMarker(nameof(ScanSceneFindDependancies));
            ScanSceneFindDependancies.Begin();
            // find used by in scene
            Scene scene = SceneManager.GetActiveScene();

            GameObject[] rootObjects = scene.GetRootGameObjects();
            List<(Component component, long fileID)> components = new List<(Component, long)>();
            List<Component> AllComponents = new List<Component>();
            // Find the object from the file ID (unity doesn't expose this so reflection is neeeded)
            PropertyInfo inspectorModeProperty = typeof(SerializedObject).GetProperty("inspectorMode", BindingFlags.NonPublic | BindingFlags.Instance);
            List<int> SelectedComponents = new List<int>();
            if (selected is GameObject)
            {
                GameObject selectedGameObject = selected as GameObject;
                Component[] comps = selectedGameObject.GetComponents<Component>();
                for (int j = 0; j < comps.Length; j++)
                {
                    SelectedComponents.Add(comps[j].GetInstanceID());
                    if (comps[j] == null)
                        continue;

                    if (comps[j].gameObject == null)
                        continue;

                    if (PrefabUtility.GetPrefabInstanceStatus(comps[j].gameObject) == PrefabInstanceStatus.Connected)
                    {
                        var root = PrefabUtility.GetCorrespondingObjectFromOriginalSource(comps[j].gameObject);
                        if (root != null)
                            SceneDependancies.Add(root);
                    }

                    SerializedObject serializedObject = null;

                    // L unity, sometimes this explodes. If the object is like half deleted or transient or something idk
                    try { serializedObject = new SerializedObject(comps[j]); }
                    catch { continue; }

                    SerializedProperty prop = serializedObject.GetIterator();
                    while (prop.NextVisible(true))
                    {
                        if (prop.propertyType != SerializedPropertyType.ObjectReference)
                            continue;

                        string path2 = AssetDatabase.GetAssetPath(prop.objectReferenceValue);
                        if (path2 != null && path2 != "")
                        {
                            if (path2.StartsWith("Assets") && prop.objectReferenceValue != selected)
                                SceneDependancies.Add(prop.objectReferenceValue);
                        }
                        else
                        {
                            if (prop.objectReferenceValue is Component)
                            {
                                GameObject g = (prop.objectReferenceValue as Component).gameObject;
                                if (g != selected)
                                    SceneDependancies.Add(g);
                            }
                            if (prop.objectReferenceValue is GameObject)
                            {
                                GameObject g = prop.objectReferenceValue as GameObject;
                                if (g != selected)
                                    SceneDependancies.Add(g);
                            }
                        }
                    }
                }
            }

            ScanSceneFindDependancies.End();

            ProfilerMarker ScanSceneFindDependants = new ProfilerMarker(nameof(ScanSceneFindDependants));
            ScanSceneFindDependants.Begin();
            int selectedID = selected.GetInstanceID();
            for (int i = 0; i < rootObjects.Length; i++)
            {
                //ProfilerMarker ScanRootObject = new ProfilerMarker(rootObjects[i].name);
                //ScanRootObject.Begin();
                HashSet<GameObject> AllGameObjects = new HashSet<GameObject>();
                EditorUtility.DisplayProgressBar("Scanning for dependents in Scene", rootObjects[i].name, Mathf.Lerp(0.5f, 1.0f, (float)i / (rootObjects.Length)));
                Component[] comps = rootObjects[i].GetComponentsInChildren<Component>(true);
                for (int j = 0; j < comps.Length; j++)
                {
                    if (comps[j] == null)
                        continue;

                    if (comps[j] is Transform)
                    {
                        if (PrefabUtility.GetPrefabInstanceStatus(comps[j].gameObject) == PrefabInstanceStatus.Connected)
                        {
                            var root = PrefabUtility.GetCorrespondingObjectFromOriginalSource(comps[j].gameObject);
                            if (root == selected && selected != comps[j].gameObject)
                                SceneDependants.Add(comps[j].gameObject);
                        }

                        continue;
                    }

                    if (SceneDependants.Contains(comps[j].gameObject))
                        continue;

                    //ProfilerMarker ComponentMarker = new ProfilerMarker(comps[j].name);
                    //ComponentMarker.Begin();
                    SerializedObject serializedObject = null;

                    // L unity, sometimes this explodes. If the object is like half deleted or transient or something idk
                    try { serializedObject = new SerializedObject(comps[j]); }
                    catch
                    {
                        //ComponentMarker.End();
                        continue;
                    }


                    SerializedProperty prop = serializedObject.GetIterator();
                    while (prop.NextVisible(true))
                    {
                        //ProfilerMarker PropertyMarker = new ProfilerMarker(prop.name);
                        //PropertyMarker.Begin();

                        if (prop.propertyType != SerializedPropertyType.ObjectReference)
                        {
                            //PropertyMarker.End();
                            continue;
                        }

                        int obj = prop.objectReferenceInstanceIDValue;
                        if (selectedID == obj && selected != comps[j].gameObject)
                        {
                            SceneDependants.Add(comps[j].gameObject);
                            //PropertyMarker.End();
                            break;
                        }
                        for (int k = 0; k < SelectedComponents.Count; k++)
                        {
                            if (SelectedComponents[k] == obj)
                            {
                                SceneDependants.Add(comps[j].gameObject);
                            }
                        }
                        //PropertyMarker.End();
                    }
                    //ComponentMarker.End();
                }
                //ScanRootObject.End();
            }
            ScanSceneFindDependants.End();
        }
        //else
        //{
        //    SceneUsedBy = new GameObject[] { };
        //    SceneUses = new GameObject[] { };
        //}

        SceneUsedBy = SceneDependants.ToArray();
        SceneUses = SceneDependancies.ToArray();
        //Uses = Dependancies.ToArray();

        Find.End();
        EditorUtility.ClearProgressBar();
    }

    private static string NormalizePath(string p) => p.Replace('\\', '/');

    private static bool IsProjectAsset(UnityEngine.Object o)
    {
        var path = AssetDatabase.GetAssetPath(o);
        return !string.IsNullOrEmpty(path) && path.StartsWith("Assets/");
    }
}
