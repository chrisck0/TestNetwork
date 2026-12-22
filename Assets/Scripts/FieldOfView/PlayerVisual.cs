using UnityEngine;
using UnityEngine.Rendering;

public class PlayerVisual : MonoBehaviour
{
    private Renderer _renderer;

    private void Awake() => CacheComponents();
    
    public void ShowShadow()
    {
        _renderer.shadowCastingMode = ShadowCastingMode.On;
    }

    public void HideShadow()
    {
        _renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void CacheComponents()
    {
        _renderer = GetComponent<Renderer>();
    }
}
