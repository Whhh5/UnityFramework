using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

[Preserve]
public class CodePreserve : MonoBehaviour
{
    private void Awake()
    {
        var set = new HashSet<int>();
        set.Add(1);
        set.Add(2);
        set.Add(3);
        foreach (var item in set)
        {
            Debug.Log($"test codepreserve: {set}: {item}");
        }
    }
}
