using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ObjectiveRecord
{
    public string id;
    [TextArea] public string text;
    public bool complete;
}

[Serializable]
class ObjectiveSaveData
{
    public List<ObjectiveRecord> records = new List<ObjectiveRecord>();
}

/// <summary>Scene objective list, corner HUD and short subtitle channel.</summary>
public sealed class GameObjectiveSystem : MonoBehaviour
{
    public static GameObjectiveSystem Instance { get; private set; }
    public static event Action<string> ObjectiveCompleted;
    [SerializeField] List<ObjectiveRecord> objectives = new List<ObjectiveRecord>();
    [SerializeField, Min(.1f)] float notificationSeconds = 4f;
    string subtitle;
    float subtitleUntil, noticeUntil;
    string notice;
    float changedAt;

    public bool HideObjectiveHud { get; set; }
    public IReadOnlyList<ObjectiveRecord> Objectives => objectives;
    public string CurrentObjective
    {
        get { foreach (var item in objectives) if (item != null && !item.complete) return item.text; return string.Empty; }
    }

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void SetObjective(string id, string text, bool prioritize = false)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text)) return;
        var found = objectives.Find(x => x != null && x.id == id);
        if (found == null) { found = new ObjectiveRecord { id = id }; objectives.Add(found); }
        if (found.complete) return;
        found.text = text;
        if (prioritize) { objectives.Remove(found); objectives.Insert(0, found); }
        notice = "NEW OBJECTIVE";
        noticeUntil = Time.unscaledTime + notificationSeconds;
        changedAt = Time.unscaledTime;
        GameAudioDirector.Play(GameAudioCue.ObjectiveNew, transform.position, .6f);
    }

    public void CompleteObjective(string id)
    {
        var found = objectives.Find(x => x != null && x.id == id);
        if (found == null || found.complete) return;
        found.complete = true;
        ObjectiveCompleted?.Invoke(id);
        notice = "OBJECTIVE COMPLETE";
        noticeUntil = Time.unscaledTime + notificationSeconds;
        changedAt = Time.unscaledTime;
        GameAudioDirector.Play(GameAudioCue.ObjectiveComplete, transform.position, .6f);
    }

    public void ShowSubtitle(string text, float seconds = 4f)
    {
        subtitle = text;
        subtitleUntil = Time.unscaledTime + Mathf.Max(.1f, seconds);
    }

    public void ResetObjectives()
    {
        HideObjectiveHud = false; objectives.Clear(); notice = string.Empty; subtitle = string.Empty;
    }

    public string CaptureSaveState()
    {
        var data = new ObjectiveSaveData();
        foreach (var item in objectives)
            if (item != null) data.records.Add(new ObjectiveRecord { id = item.id, text = item.text, complete = item.complete });
        return JsonUtility.ToJson(data);
    }

    public void RestoreSaveState(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        var data = JsonUtility.FromJson<ObjectiveSaveData>(json);
        if (data == null || data.records == null) return;
        objectives.Clear();
        objectives.AddRange(data.records.FindAll(record => record != null));
    }

    void OnGUI()
    {
        if (Time.timeScale == 0f || !GameHUDVisibility.Visible) return;
        float alpha = Mathf.Clamp01((Time.unscaledTime - changedAt) / .25f);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        if (!HideObjectiveHud && Time.unscaledTime < noticeUntil && !string.IsNullOrEmpty(notice))
        {
            GUI.color = new Color(.92f, .68f, .27f, 1f);
            GUI.Label(new Rect(Screen.width - 365, 34, 330, 24), notice, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 12, fontStyle = FontStyle.Bold });
        }
        string current = HideObjectiveHud ? string.Empty : CurrentObjective;
        if (!string.IsNullOrEmpty(current))
        {
            GUI.color = new Color(.035f, .045f, .05f, .84f);
            GUI.DrawTexture(new Rect(Screen.width - 390, 62, 356, 62), Texture2D.whiteTexture);
            GUI.color = new Color(.95f, .9f, .77f, 1f);
            GUI.Label(new Rect(Screen.width - 370, 70, 318, 46), current, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 16, wordWrap = true });
        }
        if (Time.unscaledTime < subtitleUntil && !string.IsNullOrEmpty(subtitle))
        {
            GUI.color = new Color(.025f, .03f, .035f, .82f);
            GUI.DrawTexture(new Rect(Screen.width * .2f, Screen.height - 170, Screen.width * .6f, 64), Texture2D.whiteTexture);
            GUI.color = new Color(.96f, .91f, .78f, 1f);
            GUI.Label(new Rect(Screen.width * .22f, Screen.height - 162, Screen.width * .56f, 48), subtitle, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18, wordWrap = true });
        }
        GUI.color = Color.white;
    }
}
