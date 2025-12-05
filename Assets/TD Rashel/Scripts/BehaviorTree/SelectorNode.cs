using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SelectorNode : BTNode
{
    private BTNode[] nodes;

    public SelectorNode(params BTNode[] nodes)
    {
        this.nodes = nodes;
    }

    public override bool Tick()
    {
        foreach (var node in nodes)
        {
            if (node.Tick()) return true;
        }
        return false;
    }
}
