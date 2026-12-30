#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using LivingCity;

// The preview lives for the rest of this Play session. Saving is disabled before any edit.
public sealed class LivingCityInspector : EditorWindow {
    [MenuItem("Vroom/Living City inspector")]
    static void Open()=>GetWindow<LivingCityInspector>("Living City");
    void OnInspectorUpdate()=>Repaint();
    void OnGUI(){
        var game=Application.isPlaying?Object.FindFirstObjectByType<Chennai>():null;
        if(game)game.DrawCityInspector();
        else EditorGUILayout.HelpBox("Enter Play mode in the Chennai scene.",MessageType.Info);
    }
}

public sealed partial class Chennai {
    bool isolatedPreview;
    public void DrawCityInspector(){
        if(story==null||review)return;
        EditorGUILayout.LabelField($"Day {story.day}    {story.clockHour:00.00} h     Rs {story.cash}    {patrol.state}");
        if(!isolatedPreview){
            if(GUILayout.Button("Preview changes until Play mode ends")){
                storyFile=null;
                isolatedPreview=true;
            }
        }else{
            var hour=EditorGUILayout.Slider("Hour",story.clockHour,0,23.99f);
            if(!Mathf.Approximately(hour,story.clockHour)){story.clockHour=hour;SyncClockFromStory();}
            weatherMode=(WeatherMode)EditorGUILayout.EnumPopup("Weather",weatherMode);
            story.trustMadhavan=EditorGUILayout.IntSlider("Madhavan",story.trustMadhavan,-10,20);
            story.trustLakshmi=EditorGUILayout.IntSlider("Lakshmi",story.trustLakshmi,-10,20);
            story.trustMeenakshi=EditorGUILayout.IntSlider("Meenakshi",story.trustMeenakshi,-10,20);
            story.respectDurga=EditorGUILayout.IntSlider("Durga",story.respectDurga,-10,20);
            story.standingVikram=EditorGUILayout.IntSlider("Vikram",story.standingVikram,-10,20);
            story.tracked=(MissionId)EditorGUILayout.EnumPopup("Mission",story.tracked);
            var rec=story.GetRecord(story.tracked);
            rec.state=(MissionState)EditorGUILayout.EnumPopup("State",rec.state);
            rec.step=EditorGUILayout.IntSlider("Step",rec.step,0,MissionCatalog.Get(rec.id).steps.Length-1);
        }
        EditorGUILayout.LabelField("Recent events",EditorStyles.boldLabel);
        for(int i=0;i<Mathf.Min(6,story.messages.Count);i++)
            EditorGUILayout.LabelField($"Day {story.messages[i].day}    {story.messages[i].id}");
        foreach(var id in story.heardBulletins)EditorGUILayout.LabelField("FM    "+id);
    }
}
#endif
