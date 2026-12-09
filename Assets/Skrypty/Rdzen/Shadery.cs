using System.Collections.Generic;
using UnityEngine;

// Shadery dla materiałów tworzonych w kodzie (paski zdrowia, efekty, łup). W zbudowanej grze Unity wycina shadery,
// do których nie odwołuje się żaden materiał - wtedy Shader.Find zwraca null i "new Material(null)" wywraca skrypt
// (tak padały paski zdrowia i start jednostek). Shadery URP Unlit i Particles/Unlit są w "Always Included Shaders"
// (ProjectSettings/GraphicsSettings), a tu - gdyby jednak czegoś brakowało - jest zamiennik zamiast wyjątku.
public static class Shadery
{
    static readonly Dictionary<string, Shader> znalezione = new Dictionary<string, Shader>();
    static readonly string[] Zamienniki =
    {
        "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit", "Universal Render Pipeline/Lit",
        "Sprites/Default", "Unlit/Color", "Hidden/InternalErrorShader"
    };

    public static Shader Znajdz(string nazwa)
    {
        Shader s;
        if (znalezione.TryGetValue(nazwa, out s) && s != null)
            return s;
        s = Shader.Find(nazwa);
        if (s == null)
        {
            foreach (string z in Zamienniki)
            {
                s = Shader.Find(z);
                if (s != null)
                    break;
            }
            Debug.LogWarning("[Shadery] Brak shadera '" + nazwa + "' w buildzie - używam '" + (s != null ? s.name : "brak") + "'");
        }
        znalezione[nazwa] = s;
        return s;
    }

    public static Material Material(string nazwa)
    {
        Shader s = Znajdz(nazwa);
        return s != null ? new Material(s) : new Material(Shader.Find("Hidden/InternalErrorShader"));
    }
}
