using System.Collections.Generic;
using System;

public abstract class BaseStrategy : IDispatchStrategy
{
    public abstract List<SimEvent> Dispatch(
        float currentTime, DeliverySettings config, List<Drone> drones, 
        Dictionary<int, NodeComponent> nodes, int baseNodeIndex);

    protected List<int> BuildPath(int fromNode, int toNode, int cellsPerSide)
    {
        List<int> path = new List<int>();
        
        int cells = Math.Max(2, cellsPerSide);
        if (cells % 2 != 0) cells++;
        int width = cells + 1; 

        int currentX = fromNode % width;
        int currentZ = fromNode / width;
        int targetX = toNode % width;
        int targetZ = toNode / width;

        while (currentX != targetX)
        {
            currentX += Math.Sign(targetX - currentX);
            path.Add(currentZ * width + currentX);
        }

        while (currentZ != targetZ)
        {
            currentZ += Math.Sign(targetZ - currentZ);
            path.Add(currentZ * width + currentX);
        }

        return path;
    }

    protected void CreateRouteEvents(
        Drone drone, List<int> fullStepByStepPath, int startNode, 
        float currentTime, DeliverySettings config)
    {
        drone.ClearRoute();

        int currentNode = startNode;
        float time = currentTime;
        float stepTime = (config.distBtwNodes / config.droneSpeed) * 60f;

        foreach (int nextNode in fullStepByStepPath)
        {
            SimEvent moveEv = new SimEvent(
                time: time, 
                type: EventType.DroneMove,
                droneId: drone.Id,
                nodeId: nextNode,
                fromNodeId: currentNode,
                arrivalTime: time + stepTime,
                distance: config.distBtwNodes
            );

            drone.AddEventToRoute(moveEv);
            currentNode = nextNode;
            time += stepTime; 
        }
    }

    protected float GetDistanceKm(int fromNode, int toNode, DeliverySettings config)
    {
        int cells = Math.Max(2, config.cellsPerSide);
        if (cells % 2 != 0) cells++;
        int width = cells + 1;

        int xA = fromNode % width, zA = fromNode / width;
        int xB = toNode % width, zB = toNode / width;
        int manhattanCells = Math.Abs(xA - xB) + Math.Abs(zA - zB);
        return manhattanCells * config.distBtwNodes;
    }
}