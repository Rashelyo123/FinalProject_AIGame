using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SequenceNode : BTNode
{
    private BTNode[] nodes;

    public SequenceNode(params BTNode[] nodes)
    {
        this.nodes = nodes;
    }

    public override bool Tick()
    {
        foreach (var node in nodes)
        {
            if (!node.Tick()) return false;
        }
        return true;
    }
}

