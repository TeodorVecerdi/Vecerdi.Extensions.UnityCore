using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.ObjectTemplates;

// ReSharper disable InconsistentNaming
internal enum EditorObjectTemplate {
    [InspectorName("Template/UI/Label")]
    Template_UI_Label = 0,
    [InspectorName("Template/UI/Image")]
    Template_UI_Image,
    [InspectorName("Template/UI/Vertical Scroll View")]
    Template_UI_ScrollView,
    [InspectorName("Template/UI/Primary Button")]
    Template_UI_PrimaryButton,
    [InspectorName("Template/UI/Primary Button (text)")]
    Template_UI_PrimaryButton_TextOnly,
    [InspectorName("Template/UI/Primary Button (icon)")]
    Template_UI_PrimaryButton_IconOnly,
    [InspectorName("Template/UI/Secondary Button")]
    Template_UI_SecondaryButton,
    [InspectorName("Template/UI/Secondary Button (text)")]
    Template_UI_SecondaryButton_TextOnly,
    [InspectorName("Template/UI/Secondary Button (icon)")]
    Template_UI_SecondaryButton_IconOnly,
    [InspectorName("Template/UI/Ghost Button (icon)")]
    Template_UI_GhostButton_IconOnly,
    [InspectorName("Template/UI/Link Button")]
    Template_UI_LinkButton,
    [InspectorName("Template/UI/Link Button (icon)")]
    Template_UI_LinkButton_IconOnly,
    [InspectorName("Template/UI/Horizontal Scroll View")]
    Template_UI_HorizontalScrollView,
}
// ReSharper restore InconsistentNaming
