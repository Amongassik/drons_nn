using System.Collections.Generic;
using System;

public class SquareTestStrategy : BaseStrategy
{
    public override List<SimEvent> Dispatch(
        float currentTime, 
        DeliverySettings config, 
        List<Drone> drones, 
        Dictionary<int, NodeComponent> nodes,
        int baseNodeIndex)
    {
        List<SimEvent> newEvents = new List<SimEvent>();

        // 1. Берем первого свободного дрона
        Drone drone = drones.Find(d => d.State == DroneState.Free);
        if (drone == null) return newEvents;

        int baseNode = baseNodeIndex;
        int width = config.cellsPerSide + 1;

        // 2. Задаем ОПОРНЫЕ ТОЧКИ (Waypoints) маршрута
        // Мы хотим сделать квадрат: База -> Вправо -> Вправо-Вниз -> Вниз -> База
        List<int> waypoints = new List<int>
        {
            baseNode + 1,               // Точка 1: вправо
            baseNode + 1 + width,       // Точка 2: вправо-вниз
            baseNode + width,           // Точка 3: вниз
            baseNode                    // Точка 4: возврат на базу
        };

        // 3. Строим полный пошаговый путь (через метод из BaseStrategy)
        List<int> fullStepByStepPath = new List<int>();
        int currentNode = baseNode;

        foreach (int targetNode in waypoints)
        {
            // Строим путь от текущей точки до следующей и добавляем в общий список
            fullStepByStepPath.AddRange(BuildPath(currentNode, targetNode, config.cellsPerSide));
            currentNode = targetNode;
        }

        // 4. Генерируем события и пихаем их в личный маршрут дрона (drone.Route)
        CreateRouteEvents(
            drone, 
            fullStepByStepPath, 
            baseNode, 
            currentTime, 
            config
        );

        // 5. Меняем состояние дрона, чтобы он не взял другой заказ
        drone.State = DroneState.Flying;

        // 6. Достаем ПЕРВОЕ событие из маршрута дрона и отдаем Ядру
        // (Ядро положит его в глобальную очередь, и оно сработает в 100-ю минуту)
        if (drone.TryPeekNextEvent(out SimEvent firstEv))
        {
            drone.DequeueNextEvent();
            newEvents.Add(firstEv);
        }

        return newEvents;
    }
}