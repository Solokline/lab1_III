
# Диаграммы архитектуры NPC

## 1. Конечный автомат (FSM)

Конечный автомат управляет поведением NPC посредством пяти состояний:
Patrol, Alert, Chase, Attack и Search.

```mermaid
stateDiagram-v2
    [*] --> Patrol

    Patrol --> Alert: Player detected
    Alert --> Chase: Visible for 1 second
    Alert --> Patrol: Lost visibility

    Chase --> Attack: Distance <= 1.5 m
    Attack --> Chase: Distance > 1.5 m

    Chase --> Search: Lost for 3 seconds
    Attack --> Search: Lost for 3 seconds

    Search --> Chase: Player detected again
    Search --> Patrol: Search timeout (10 seconds)
```

### Описание состояний FSM

| Состояние | Описание |
|---|---|
| Patrol | Перемещение между контрольными точками |
| Alert | Подтверждение обнаружения игрока |
| Chase | Преследование игрока или движение к его последней известной позиции |
| Attack | Выполнение атаки при нахождении игрока в радиусе 1,5 м |
| Search | Поиск игрока в районе последней известной позиции |

## 2. Дерево поведения (Behavior Tree)

Для управления NPC используется реактивное дерево поведения,
построенное на основе Selector, Sequence, Condition и Action.

```mermaid
flowchart TD
    Root["Selector"] --> Visible["Sequence: Player visible"]
    Root --> Lost["Sequence: Previously confirmed player"]
    Root --> Patrol["Action: Patrol"]

    Visible --> CheckVisible{"CanSeePlayer?"}
    CheckVisible --> HandleVisible["HandleVisiblePlayer"]

    Lost --> Confirmed{"Confirmed player?"}
    Confirmed --> HandleLost["HandleLostTarget"]

    HandleVisible --> Alert["Alert: Confirm visibility for 1 second"]
    HandleVisible --> Chase["Chase: Move towards player"]
    HandleVisible --> Attack["Attack: Distance <= 1.5 m"]

    HandleLost --> LostTimer["Chase last known position: 3 seconds"]
    LostTimer --> Search["Search: 10 seconds"]

    Search --> Found{"Player visible again?"}
    Found -->|Yes| Chase
    Found -->|No, timeout| Patrol
```

### Описание основных узлов

| Узел | Назначение |
|---|---|
| Selector | Проверяет ветви дерева по приоритету |
| Sequence | Последовательно проверяет условия и выполняет действия |
| Condition | Проверяет наличие условия |
| Action | Выполняет соответствующее действие |
| Patrol | Обеспечивает патрулирование территории |
| HandleVisiblePlayer | Обрабатывает обнаружение, преследование и атаку |
| HandleLostTarget | Обрабатывает потерю игрока и последующий поиск |

## 3. Общие параметры поведения

Обе архитектуры используют одинаковые параметры:

| Параметр | Значение |
|---|---:|
| Дальность обнаружения | 10 м |
| Угол обзора | 120° |
| Подтверждение обнаружения | 1 с |
| Радиус атаки | 1,5 м |
| Время потери цели | 3 с |
| Время поиска | 10 с |

## 4. Сравнение архитектур

FSM представляет поведение NPC в виде набора состояний и явно заданных переходов между ними.

Behavior Tree использует иерархию узлов, позволяющую задавать приоритеты выполнения условий и действий.

В данной работе обе архитектуры реализуют одинаковый набор игровых сценариев и используют общие компоненты восприятия и передвижения NPC.
