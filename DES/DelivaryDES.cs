using System.Collections.Generic;
using System;
public class DeliveryDES
{
    private readonly DeliverySettings _config;
    private IDispatchStrategy _strategy;
    private readonly PriorityQueue<SimEvent, double> _queue = new PriorityQueue<SimEvent, double>();
    private readonly Dictionary<int, OrderGenerator> _generators = new Dictionary<int, OrderGenerator>();
    
    public readonly Dictionary<int, NodeComponent> nodes = new Dictionary<int, NodeComponent>();
    public readonly List<Drone> drones = new List<Drone>(); 
    
    public float CurrentTime { get; private set; } = 0f;
    public int BaseNodeIndex { get; private set; }

    public DeliveryDES(DeliverySettings config)
    {
        _config = config;
        BaseNodeIndex = _config.BaseNodeIndex;
    }

    // private void Test()
    // {
    //         if (nodes.Count == 0 || drones.Count == 0) return;

    //     // 1. Берем первый узел из словаря
    //     int targetNodeId = -1;
    //     foreach (var kvp in nodes) { targetNodeId = kvp.Key; break; }

    //     // 2. Спавним заказ в этом узле на 10-й минуте
    //     nodes[targetNodeId].AddOrder();
    //     _queue.Enqueue(new SimEvent(10f, EventType.OrderSpawn, -1, targetNodeId), 10f);

    //     // 3. Готовим дрона (грузим ему 1 заказ, чтобы он мог его "сдать")
    //     var drone = drones[0];
    //     drone.LoadAtBase(1);
    //     drone.State = DroneState.Flying;

    //     // 4. Отправляем дрона в полет к этому узлу. 
    //     // Он вылетает на 100-й минуте, прилетает на 120-ю.
    //     SimEvent delEv = new SimEvent(
    //         time: 100f, // Время вылета
    //         type: EventType.DroneArrive,
    //         droneId: drone.Id,
    //         nodeId: targetNodeId, // Куда летит
    //         fromNodeId: BaseNodeIndex, // Откуда
    //         arrivalTime: 120f, // Время прилета
    //         distance: 10f // Дистанция
    //     );

    //     SimEvent moveEv = new SimEvent(
    //         time: 100f, // Время вылета
    //         type: EventType.DroneMove,
    //         droneId: drone.Id,
    //         nodeId: targetNodeId, // Куда летит
    //         fromNodeId: BaseNodeIndex, // Откуда
    //         arrivalTime: 120f, // Время прилета
    //         distance: 10f // Дистанция
    //     );

        

    //     _queue.Enqueue(delEv, delEv.time);
    //     _queue.Enqueue(moveEv, moveEv.time);
    // }

    public void Start()
    {
        _queue.Clear();

        switch (_config.strategy)
        {
            case StrategyEnum.Greedy:
                _strategy = new GreedyStrategy();
                break;
            case StrategyEnum.Profit:
                _strategy = new ProfitStrategy();
                break;
            default:
                _strategy = new GreedyStrategy();
                break;
        }

        for(int i = 0; i < _config.droneCount; i++)
            drones.Add(new Drone(i, _config.droneCharge, _config.droneConsumptionCharge, _config.droneCapacity,_config.BaseNodeIndex));

        foreach(int node in _config.nodesWithHouses)
            nodes[node] = new NodeComponent(node);

        foreach(int node in _config.HotPoints)
            _generators[node] = new OrderGenerator(_config, nodes[node], true, node);
        
        foreach(int node in _config.ColdPoints)
            _generators[node] = new OrderGenerator(_config, nodes[node], false, node);

        foreach(var gen in _generators.Values)
        {
            SimEvent spawn = gen.CreateSpawnEvent(0f);
            _queue.Enqueue(spawn, spawn.time);
        }
    }

    public List<SimEvent> Tick(float targetTime)
    {
        var occurredEvents = new List<SimEvent>();

        while(_queue.TryPeek(out var ev) && ev.time <= targetTime)
        {
            _queue.Dequeue();
            CurrentTime = ev.time;
            occurredEvents.Add(ev);

            switch (ev.type)
            {
                case EventType.OrderSpawn:
                    HandleOrderSpawn(ev);
                    break;
                case EventType.DroneMove:
                    HandleDroneMove(ev);
                    break;
                case EventType.DroneArrive:
                    HandleDroneArrive(ev);
                    break;
                case EventType.DroneEndCharge:
                    HandleDroneEndCharge(ev);
                    break;
            }
        }

        var newEvents = _strategy.Dispatch(
            currentTime: targetTime, 
            config: _config,
            drones: drones,
            nodes: nodes,
            baseNodeIndex: BaseNodeIndex
        );

        foreach (var newEv in newEvents)
        {
            _queue.Enqueue(newEv, newEv.time);
        }
        return occurredEvents;
    }

    private void HandleOrderSpawn(SimEvent ev)
    {
        if (_generators.TryGetValue(ev.nodeId, out var gen))
        {
            gen.SpawnOrder();
            SimEvent nextSpawn = gen.CreateSpawnEvent(CurrentTime);
            _queue.Enqueue(nextSpawn, nextSpawn.time);
            _config.CountOfGeneratedOrders += 1;
        }
    }

    private void HandleDroneMove(SimEvent ev)
    {
        var drone = drones[ev.droneId];
        drone.State = DroneState.Flying;

        SimEvent arriveEv = new SimEvent(
            time: ev.arrivalTime, 
            type: EventType.DroneArrive, 
            droneId: ev.droneId, 
            nodeId: ev.nodeId,
            fromNodeId: ev.fromNodeId, 
            distance: ev.distance
        );
        _queue.Enqueue(arriveEv, arriveEv.time);
    }

    private void HandleDroneArrive(SimEvent ev)
    {
        var drone = drones[ev.droneId];

        drone.Flew(ev.distance);
        drone.CurrentNodeIndex = ev.nodeId;

        if (ev.nodeId == BaseNodeIndex)
            HandleDroneAtBase(drone);
        else
            HandleDroneAtNode(drone, ev.nodeId);

        EnqueueNextEventFromDroneRoute(drone);
    }

    private void HandleDroneEndCharge(SimEvent ev)
    {
        var drone = drones[ev.droneId];
        drone.FinishCharging();
    }

    private void HandleDroneAtBase(Drone drone)
    {
        drone.GiveAll();
        float spentCharge = drone.FullCharge - drone.CurrentCharge;
        _config.profit -= spentCharge * _config.costOfConsumption;

        if (drone.NeedsCharge)
        {
            drone.State = DroneState.Charging;
            var chargeEv = new SimEvent(CurrentTime + _config.droneChargeTime, EventType.DroneEndCharge, drone.Id, BaseNodeIndex, -1);
            _queue.Enqueue(chargeEv, chargeEv.time);
        }
        else
        {
            drone.State = DroneState.Free;
        }
    }

    private void HandleDroneAtNode(Drone drone, int nodeId)
    {
        if (!nodes.TryGetValue(nodeId, out NodeComponent node)) return;
        node.isTargeted = false; 
        
        int assignedAmount = drone.GetDropOffAmount(nodeId);
        if (assignedAmount <= 0) return;

        int actualDrop = Math.Min(assignedAmount, node.orderCount);
        
        if (actualDrop <= 0) return;

        // 3. Отдаем заказы
        drone.DropOffAtNode(nodeId, actualDrop);
        node.orderCount -= actualDrop;

        _config.CountOfDeliverdOrders += actualDrop;
        _config.profit += _config.orderCost * actualDrop;

        for (int i = 0; i < actualDrop; i++)
        {
            var delEv = new SimEvent(CurrentTime, EventType.OrderDelivared, drone.Id, nodeId);
            _queue.Enqueue(delEv, CurrentTime);
        }
    }

    private void EnqueueNextEventFromDroneRoute(Drone drone)
    {
        if (drone.TryPeekNextEvent(out var nextEv))
        {
            drone.DequeueNextEvent();
            _queue.Enqueue(nextEv, nextEv.time);
        }
    }
}