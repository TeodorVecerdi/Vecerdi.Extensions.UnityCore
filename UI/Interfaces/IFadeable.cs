using LitMotion;
using LitMotion.Adapters;

namespace Vecerdi.Extensions.UnityCore.UI.Interfaces;

public interface IFadeable {
    bool IsValid { get; }
    float Alpha { get; set; }
    bool SupportsRaycasting { get; }
    bool ManageRaycasting { get; set; }
    bool RaycastTarget { get; set; }

    MotionHandle AnimateAlpha(float alpha, float duration, Action<MotionBuilder<float, NoOptions, FloatMotionAdapter>>? configure = null);
    MotionHandle AnimateAlpha(float fromAlpha, float toAlpha, float duration, Action<MotionBuilder<float, NoOptions, FloatMotionAdapter>>? configure = null);
    void CancelAlphaAnimation();
}
