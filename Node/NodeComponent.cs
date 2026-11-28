using System.Collections.Generic;

public class NodeComponent
{
    public int orderCount = 0;
    private int _nodeId;
    public bool isTargeted = false; 

    public NodeComponent(int nodeId)
    {
        _nodeId = nodeId;
    }

    public int NodeId => _nodeId;

    public void AddOrder()
    {
        orderCount++;
    }

    public bool filled => orderCount > 0;

    public bool RemoveOrder()
    {
        if (orderCount <= 0) return false;
        
        orderCount--;
        
        return true;
    }
}