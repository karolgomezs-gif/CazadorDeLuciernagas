using UnityEngine;
/// Pulso visual suave del núcleo, conserva el tamaño original.
public class PulsoVisual : MonoBehaviour
{
    Vector3 escala;
    public float fase;
    void Start() { escala=transform.localScale; }
    void Update() { transform.localScale=escala*(1+.07f*Mathf.Sin(Time.time*3+fase)); }
}
