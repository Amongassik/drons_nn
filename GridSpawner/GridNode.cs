using System;
using UnityEngine;


[Serializable]
public struct GridNode
{
    public int index;
    public Vector3 position;

    public GridNode(int index, Vector3 position)
    {
        this.index = index;
        this.position = position;
    }
}