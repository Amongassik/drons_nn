using System.Collections.Generic;
using UnityEngine; 
using System;

public class ProfitStrategy : BaseStrategy
{
    public override List<SimEvent> Dispatch(
        float currentTime, 
        DeliverySettings config, 
        List<Drone> drones, 
        Dictionary<int, NodeComponent> nodes,
        int baseNodeIndex)
    {
        List<SimEvent> newEvents = new List<SimEvent>();

        Drone idleDrone = drones.Find(d => d.State == DroneState.Free);
        if (idleDrone == null) return newEvents;

        // Список кортежей: (узел, чистая прибыль)
        List<(NodeComponent node, float profit)> profitableTargets = new List<(NodeComponent, float)>();

        foreach (var node in nodes.Values)
        {
            if (!node.filled || node.orderCount <= 0 || node.isTargeted) continue;

            float distOneWay = GetDistanceKm(baseNodeIndex, node.NodeId, config);
            float totalDist = distOneWay * 2f; // Туда и обратно

            int takeableOrders = Mathf.Min(node.orderCount, config.droneCapacity);
            
            float income = takeableOrders * config.orderCost; 
            float expenses = (totalDist * config.droneConsumptionCharge) * config.costOfConsumption;
            float netProfit = income - expenses;

            // Если рейс окупается, добавляем в список
            if (netProfit > 0)
            {
                profitableTargets.Add((node, netProfit));
            }
        }

        if (profitableTargets.Count == 0) return newEvents;

        // Сортируем по убыванию прибыли
        profitableTargets.Sort((a, b) => b.profit.CompareTo(a.profit));

        List<int> waypoints = new List<int> { baseNodeIndex };
        int ordersToLoad = 0;

        // ИСПРАВЛЕНО: перебираем profitableTargets, а не availableTargets
        foreach (var targetData in profitableTargets)
        {
            if (ordersToLoad >= config.droneCapacity) break;
            
            NodeComponent targetNode = targetData.node;
            
            int take = Mathf.Min(config.droneCapacity - ordersToLoad, targetNode.orderCount);
            
            if (take > 0)
            {
                waypoints.Add(targetNode.NodeId);
                targetNode.isTargeted = true; 
                
                idleDrone.LoadForNode(targetNode.NodeId, take); 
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

        if (idleDrone.TryPeekNextEvent(out SimEvent firstEv))
        {
            idleDrone.DequeueNextEvent();
            newEvents.Add(firstEv);
            idleDrone.State = DroneState.Flying;
        }

        return newEvents;
    }
}