using LitMotion;
using LitMotion.Adapters;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.UI.Interfaces;

public interface IScaleable {
    bool IsValid { get; }
    Vector3 Scale { get; set; }

    MotionHandle AnimateScale(Vector3 scale, float duration, Action<MotionBuilder<Vector3, NoOptions, Vector3MotionAdapter>>? configure = null);
    MotionHandle AnimateScale(Vector3 fromScale, Vector3 toScale, float duration, Action<MotionBuilder<Vector3, NoOptions, Vector3MotionAdapter>>? configure = null);
    void CancelScaleAnimation();
}
