using System;
using System.Collections.Generic;
public enum DroneState
{
    Free,
    Flying,
    Charging,
}

public class Drone
{
    public int Id {get; private set;}
    private readonly int _maxCapacity;
    private readonly float _fullCharge;
    private readonly float _consumptionPerKm;

    public Dictionary<int, int> CargoManifest { get; private set; } = new Dictionary<int, int>();

    public DroneState State { get; set; } = DroneState.Free;
    public int CurrentNodeIndex { get; set; }

    // отсюда получают все уже просчитанные ивенты
    public Queue<SimEvent> Route = new Queue<SimEvent>(); // маршрут дрона (отправка прибытие отдача заказа зарядка)
    public int CurrentCargo { get; private set; } = 0;
    public float CurrentCharge { get; private set; }



    public Drone(int id, float fullCharge, float consumptionPerKm, int maxCapacity, int startNodeIndex)
    {
        Id = id;
        _fullCharge = fullCharge;
        _consumptionPerKm = consumptionPerKm;
        _maxCapacity = maxCapacity;
        CurrentCharge = fullCharge;
        CurrentNodeIndex = startNodeIndex;
    }

    public void AddEventToRoute(SimEvent ev)
    {
        Route.Enqueue(ev);
    }

    public bool TryPeekNextEvent(out SimEvent ev)
    {
        return Route.TryPeek(out ev);
    }

    public SimEvent DequeueNextEvent()
    {
        return Route.Dequeue();
    }

    public void ClearRoute()
    {
        Route.Clear();
    }

    public int LoadAtBase(int availableOrdersAtBase)
    {
        if (State != DroneState.Free) return 0;

        int spaceLeft = _maxCapacity - CurrentCargo;
        int toLoad = Math.Min(spaceLeft, availableOrdersAtBase);
        
        CurrentCargo += toLoad;
        return toLoad;
    }

    public bool DeliverOrder()
    {
        if (CurrentCargo <= 0) return false;
        CurrentCargo--;
        return true;
    }

    public void Flew(float distanceKm)
    {
        CurrentCharge -= _consumptionPerKm * distanceKm;
        if (CurrentCharge < 0) CurrentCharge = 0;
    }

    public bool HasChargeFor(float distanceKm)
    {
        float requiredCharge = _consumptionPerKm * distanceKm;
        return CurrentCharge >= requiredCharge;
    }

    public void FinishCharging()
    {
        CurrentCharge = _fullCharge;
        State = DroneState.Free;
    }

    public int LoadForNode(int nodeId, int count)
    {
        if (State != DroneState.Free) return 0;

        int spaceLeft = _maxCapacity - CurrentCargo;
        int toLoad = Math.Min(spaceLeft, count);
        
        if (toLoad <= 0) return 0;

        CurrentCargo += toLoad;
        
        if (!CargoManifest.ContainsKey(nodeId))
            CargoManifest[nodeId] = 0;
            
        CargoManifest[nodeId] += toLoad;
        return toLoad;
    }

    public int GetDropOffAmount(int nodeId)
    {
        if (CargoManifest.TryGetValue(nodeId, out int amount))
            return amount;
        return 0;
    }

    public void DropOffAtNode(int nodeId, int amountToDrop)
    {
        if (CargoManifest.ContainsKey(nodeId))
        {
            CargoManifest[nodeId] -= amountToDrop;
            if (CargoManifest[nodeId] <= 0)
                CargoManifest.Remove(nodeId);
        }

        CurrentCargo -= amountToDrop;
        if (CurrentCargo < 0) CurrentCargo = 0;
    }

    public int GiveAll()
    {
        int weight = CurrentCargo;
        CurrentCargo = 0;
        CargoManifest.Clear();
        return weight;
    }

    public float FullCharge => _fullCharge;
    public int MaxCapacity => _maxCapacity;
    public bool IsFull => CurrentCargo >= _maxCapacity;
    public bool NeedsCharge => CurrentCharge < _fullCharge;
}