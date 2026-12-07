using UnityEngine;

public class CustomLayer : MonoBehaviour
{
    public HES_Layers layers;

    public bool Is(HES_Layers layer) // So in other scripts, I could go like GameObject.CustomLayer.Is(layer). Very intuitive.
    {
        return (layers & layer) == layer;
    }
}
