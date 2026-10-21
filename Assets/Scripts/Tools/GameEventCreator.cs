using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

#if UNITY_EDITOR
// Day 1 authoring tool
public class GameEventCreator : MonoBehaviour
{
    [Header("First Day Events")]
    public List<GameEvent> firstDayEvents = new List<GameEvent>();

    [Header("Export")]
    public MorningReportUI targetMorningReport;
    public bool overwriteExistingEvents = false;

    [Header("New Event")]
    public string eventTitle = "New Event";
    public string eventDescription = "Description of the event";
    public GameEvent.EventType eventType = GameEvent.EventType.ExternalEvent;
    public int followerImpact = 0;
    public float influenceImpact = 0f;
    public float riskImpact = 0f;

    public void AddEvent()
    {
        GameEvent newEvent = new GameEvent(
            eventTitle,
            eventDescription,
            eventType,
            followerImpact,
            influenceImpact,
            riskImpact
        );

        firstDayEvents.Add(newEvent);

        eventTitle = "New Event";
        eventDescription = "Description of the event";
        eventType = GameEvent.EventType.ExternalEvent;
        followerImpact = 0;
        influenceImpact = 0f;
        riskImpact = 0f;

        Debug.Log("Added new event to first day events list");
    }

    public void RemoveEvent(int index)
    {
        if (index >= 0 && index < firstDayEvents.Count)
        {
            firstDayEvents.RemoveAt(index);
            Debug.Log($"Removed event at index {index}");
        }
    }

    public void ApplyEventsToMorningReport()
    {
        if (targetMorningReport == null)
        {
            Debug.LogError("No target MorningReportUI assigned");
            return;
        }

        // Leave populated reports alone unless overwrite is enabled
        SerializedObject serializedObject = new SerializedObject(targetMorningReport);
        SerializedProperty firstDayEventsProperty = serializedObject.FindProperty("firstDayEvents");

        if (firstDayEventsProperty != null)
        {
            if (overwriteExistingEvents || firstDayEventsProperty.arraySize == 0)
            {
                firstDayEventsProperty.ClearArray();

                for (int i = 0; i < firstDayEvents.Count; i++)
                {
                    firstDayEventsProperty.arraySize++;
                    SerializedProperty eventProperty = firstDayEventsProperty.GetArrayElementAtIndex(i);

                    GameEvent gameEvent = firstDayEvents[i];

                    eventProperty.FindPropertyRelative("title").stringValue = gameEvent.title;
                    eventProperty.FindPropertyRelative("description").stringValue = gameEvent.description;
                    eventProperty.FindPropertyRelative("eventType").enumValueIndex = (int)gameEvent.eventType;
                    eventProperty.FindPropertyRelative("followerImpact").intValue = gameEvent.followerImpact;
                    eventProperty.FindPropertyRelative("influenceImpact").floatValue = gameEvent.influenceImpact;
                    eventProperty.FindPropertyRelative("riskImpact").floatValue = gameEvent.riskImpact;
                }

                serializedObject.ApplyModifiedProperties();

                SerializedProperty showFirstDayProperty = serializedObject.FindProperty("showReportOnFirstDay");
                if (showFirstDayProperty != null && firstDayEvents.Count > 0)
                {
                    showFirstDayProperty.boolValue = true;
                    serializedObject.ApplyModifiedProperties();
                }

                Debug.Log($"Applied {firstDayEvents.Count} events to MorningReportUI");
            }
            else
            {
                Debug.Log("Existing events found and overwriteExistingEvents is false. No changes made.");
            }
        }
        else
        {
            Debug.LogError("Could not find firstDayEvents property in MorningReportUI");
        }
    }
}

[CustomEditor(typeof(GameEventCreator))]
public class GameEventCreatorEditor : Editor
{
    private bool showEventDetails = true;

    public override void OnInspectorGUI()
    {
        GameEventCreator creator = (GameEventCreator)target;

        DrawPropertiesExcluding(serializedObject, "firstDayEvents");

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Create New Event", EditorStyles.boldLabel);
        creator.eventTitle = EditorGUILayout.TextField("Title", creator.eventTitle);
        creator.eventDescription = EditorGUILayout.TextArea(creator.eventDescription, GUILayout.Height(60));
        creator.eventType = (GameEvent.EventType)EditorGUILayout.EnumPopup("Event Type", creator.eventType);
        creator.followerImpact = EditorGUILayout.IntField("Follower Impact", creator.followerImpact);
        creator.influenceImpact = EditorGUILayout.FloatField("Influence Impact", creator.influenceImpact);
        creator.riskImpact = EditorGUILayout.FloatField("Risk Impact", creator.riskImpact);

        if (GUILayout.Button("Add Event"))
        {
            creator.AddEvent();
        }

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("First Day Events", EditorStyles.boldLabel);

        showEventDetails = EditorGUILayout.Foldout(showEventDetails, "Show Event Details");

        if (showEventDetails)
        {
            EditorGUI.indentLevel++;

            for (int i = 0; i < creator.firstDayEvents.Count; i++)
            {
                GameEvent gameEvent = creator.firstDayEvents[i];

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.LabelField($"Event {i + 1}: {gameEvent.title}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Description:", EditorStyles.miniBoldLabel);
                EditorGUILayout.LabelField(gameEvent.description, EditorStyles.wordWrappedLabel);
                EditorGUILayout.LabelField($"Type: {gameEvent.eventType}");

                string followerPrefix = gameEvent.followerImpact >= 0 ? "+" : "";
                string influencePrefix = gameEvent.influenceImpact >= 0 ? "+" : "";
                string riskPrefix = gameEvent.riskImpact >= 0 ? "+" : "";

                EditorGUILayout.LabelField($"Followers: {followerPrefix}{gameEvent.followerImpact}");
                EditorGUILayout.LabelField($"Influence: {influencePrefix}{gameEvent.influenceImpact:F1}");
                EditorGUILayout.LabelField($"Risk: {riskPrefix}{gameEvent.riskImpact:F1}%");

                if (GUILayout.Button("Remove Event"))
                {
                    creator.RemoveEvent(i);
                    GUIUtility.ExitGUI();
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }

            EditorGUI.indentLevel--;
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("Apply to Morning Report"))
        {
            creator.ApplyEventsToMorningReport();
        }

        serializedObject.ApplyModifiedProperties();
    }
}
#endif