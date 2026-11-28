public enum EventType
{
    OrderSpawn,
    DroneMove,        
    DroneArrive,      
    OrderDelivared,
    DroneEndCharge
}

public struct SimEvent
{
    public float time; 
    public EventType type;
    public int droneId; 
    public int nodeId;       
    public int orderId; 
    public float distance; 
    public int fromNodeId;   
    public float arrivalTime; 

    public SimEvent(
        float time,
        EventType type,
        int droneId,
        int nodeId,
        int fromNodeId = -1,
        float arrivalTime = 0f, 
        float distance = 0f,
        int orderId = 0
        )
    {
        this.time = time;
        this.type = type;
        this.droneId = droneId;
        this.nodeId = nodeId;
        this.orderId = orderId;
        this.fromNodeId = fromNodeId;
        this.arrivalTime = arrivalTime;
        this.distance = distance;
    }
}