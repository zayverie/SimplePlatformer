using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(LevelShapeGroup))]
public class LevelShapeGroupDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty groupName = property.FindPropertyRelative("name");
        SerializedProperty shapes = property.FindPropertyRelative("shapes");
        EditorGUI.BeginProperty(position, label, property);

        Rect line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        string title = string.IsNullOrWhiteSpace(groupName.stringValue) ? label.text : groupName.stringValue;
        property.isExpanded = EditorGUI.Foldout(line, property.isExpanded,
            $"{title} ({shapes.arraySize})", true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            EditorGUI.PropertyField(line, groupName);
            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            line.height = EditorGUI.GetPropertyHeight(shapes, true);
            EditorGUI.PropertyField(line, shapes, true);
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (property.isExpanded)
        {
            height += EditorGUIUtility.standardVerticalSpacing + EditorGUIUtility.singleLineHeight;
            height += EditorGUIUtility.standardVerticalSpacing +
                EditorGUI.GetPropertyHeight(property.FindPropertyRelative("shapes"), true);
        }
        return height;
    }
}
