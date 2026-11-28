using System.Collections.Generic;
using System;

public class GreedyStrategy : BaseStrategy
{
    public override List<SimEvent> Dispatch(
        float currentTime, DeliverySettings config, List<Drone> drones, 
        Dictionary<int, NodeComponent> nodes, int baseNodeIndex)
    {
        List<SimEvent> newEvents = new List<SimEvent>();

        Drone idleDrone = drones.Find(d => d.State == DroneState.Free);
        if (idleDrone == null) return newEvents;

        List<NodeComponent> availableTargets = new List<NodeComponent>();
        foreach (var node in nodes.Values)
        {
            // Берем только те узлы, на которые еще никто не летит
            if (node.filled && node.orderCount > 0 && !node.isTargeted) 
                availableTargets.Add(node);
        }

        if(availableTargets.Count == 0) return newEvents;

        // Сортируем по удаленности от базы (ближайшие первыми)
        availableTargets.Sort((a, b) =>
        {
           float distA = GetDistanceKm(baseNodeIndex, a.NodeId, config);
           float distB = GetDistanceKm(baseNodeIndex, b.NodeId, config);
           return distA.CompareTo(distB); 
        });

        List<int> waypoints = new List<int> { baseNodeIndex };
        int ordersToLoad = 0;

        foreach (var target in availableTargets)
        {
            if (ordersToLoad >= config.droneCapacity) break;
            
            int take = Math.Min(config.droneCapacity - ordersToLoad, target.orderCount);
            
            if (take > 0)
            {
                waypoints.Add(target.NodeId);
                target.isTargeted = true;
                
                idleDrone.LoadForNode(target.NodeId, take); 
                ordersToLoad += take;
            }
        }
        waypoints.Add(baseNodeIndex);


        List<int> fullStepByStepPath = new List<int>();
        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            fullStepByStepPath.AddRange(BuildPath(waypoints[i], waypoints[i + 1], config.cellsPerSide));
        }

        CreateRouteEvents(idleDrone, fullStepByStepPath, baseNodeIndex, currentTime, config);

        if(idleDrone.TryPeekNextEvent(out SimEvent firstEv))
        {
            idleDrone.DequeueNextEvent();
            newEvents.Add(firstEv);
            idleDrone.State = DroneState.Flying;
        }

        return newEvents;
    }
}