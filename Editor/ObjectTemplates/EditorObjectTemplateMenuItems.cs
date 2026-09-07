using UnityEditor;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.ObjectTemplates;

internal static class EditorObjectTemplateMenuItems {
    private const string MenuRoot = "GameObject/Vecerdi/";

    // Automatically generated menu items
    [MenuItem(MenuRoot + "Label", priority = 0)]
    private static void InstantiateTemplateUILabel(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_Label, command);

    [MenuItem(MenuRoot + "Image", priority = 0)]
    private static void InstantiateTemplateUIImage(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_Image, command);

    [MenuItem(MenuRoot + "Vertical Scroll View", priority = 0)]
    private static void InstantiateTemplateUIVerticalScrollView(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_ScrollView, command);

    [MenuItem(MenuRoot + "Horizontal Scroll View", priority = 0)]
    private static void InstantiateTemplateUIHorizontalScrollView(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_HorizontalScrollView, command);

    [MenuItem(MenuRoot + "Primary Button", priority = 0)]
    private static void InstantiateTemplateUIPrimaryButton(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_PrimaryButton, command);

    [MenuItem(MenuRoot + "Primary Button (text)", priority = 0)]
    private static void InstantiateTemplateUIPrimaryButtonText(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_PrimaryButton_TextOnly, command);

    [MenuItem(MenuRoot + "Secondary Button", priority = 0)]
    private static void InstantiateTemplateUISecondaryButton(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_SecondaryButton, command);

    [MenuItem(MenuRoot + "Secondary Button (text)", priority = 0)]
    private static void InstantiateTemplateUISecondaryButtonText(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_SecondaryButton_TextOnly, command);

    [MenuItem(MenuRoot + "Secondary Button (icon)", priority = 0)]
    private static void InstantiateTemplateUISecondaryButtonIcon(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_SecondaryButton_IconOnly, command);

    [MenuItem(MenuRoot + "Ghost Button (icon)", priority = 0)]
    private static void InstantiateTemplateUIGhostButtonIcon(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_GhostButton_IconOnly, command);

    [MenuItem(MenuRoot + "Link Button", priority = 0)]
    private static void InstantiateTemplateUILinkButton(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_LinkButton, command);

    [MenuItem(MenuRoot + "Link Button (icon)", priority = 0)]
    private static void InstantiateTemplateUILinkButtonIcon(MenuCommand command)
        => InstantiateTemplate(EditorObjectTemplate.Template_UI_LinkButton_IconOnly, command);

    private static void InstantiateTemplate(EditorObjectTemplate template, MenuCommand command, Action<GameObject>? configureInstance = null) {
        if (!EditorObjectTemplates.InstanceExists) {
            Debug.LogWarning(
                $"Object templates are not configured in this project: no '{EditorObjectTemplates.AssetName}' was found in an " +
                $"'{EditorObjectTemplates.DirectoryLabel}'-labeled folder. Create one (Assets > Create > Vecerdi > Editor Object Templates) " +
                $"inside such a folder to enable the {MenuRoot} menu items.");
            return;
        }

        var templateConfig = EditorObjectTemplates.Instance.GetTemplate(template);
        if (templateConfig is null) {
            Debug.LogError($"Template {template} is not configured in '{EditorObjectTemplates.AssetName}'.");
            return;
        }

        var (prefab, unpackPrefab) = templateConfig;
        Undo.IncrementCurrentGroup();
        var undoGroup = Undo.GetCurrentGroup();

        // Instantiate the template
        var objectName = GameObjectUtility.GetUniqueNameForSibling(command.context as Transform ?? null, prefab.name);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = objectName;

        if (unpackPrefab) {
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        }

        Undo.RegisterCreatedObjectUndo(instance, "Instantiate template");

        // Parent the instantiated object
        if (command.context is GameObject contextObject) {
            Undo.SetTransformParent(instance.transform, contextObject.transform, false, "Parenting instantiated object");
        }

        // Reset the transform
        Undo.RecordObject(instance.transform, "Reset transform");
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = prefab.transform.localScale;

        // Configure the instance
        if (configureInstance is not null) {
            Undo.RecordObject(instance, "Configure instance");
            configureInstance(instance);
        }

        Selection.activeGameObject = instance;
        Undo.CollapseUndoOperations(undoGroup);
    }
}
