using System.Collections.Generic;

public interface IDispatchStrategy
{
    List<SimEvent> Dispatch(
        float currentTime, 
        DeliverySettings config, 
        List<Drone> drones, 
        Dictionary<int, NodeComponent> nodes,
        int baseNodeIndex
    );
}