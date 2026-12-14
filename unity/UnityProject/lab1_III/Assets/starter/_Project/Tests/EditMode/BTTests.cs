
using Lab01.BT;
using NUnit.Framework;
using System;
using BTAction = Lab01.BT.Action;
public class BTTests
{

    [Test]
    public void Selector_ReturnsFirstNonFailure()
    {
        int calls = 0;

        var selector = new Selector(
            new Condition(() => false),
            new BTAction(() =>
            {
                calls++;
                return Status.Running;
            }),
            new BTAction(() =>
            {
                calls++;
                return Status.Success;
            })
        );

        Assert.AreEqual(Status.Running, selector.Tick());
        Assert.AreEqual(1, calls);
    }

    [Test]
    public void Selector_ReturnsFailureWhenAllChildrenFail()
    {
        var selector = new Selector(
            new Condition(() => false),
            new Condition(() => false)
        );

        Assert.AreEqual(Status.Failure, selector.Tick());
    }

    [Test]
    public void Sequence_StopsOnFailure()
    {
        int calls = 0;

        var sequence = new Sequence(
            new Condition(() => false),
            new BTAction(() =>
            {
                calls++;
                return Status.Success;
            })
        );

        Assert.AreEqual(Status.Failure, sequence.Tick());
        Assert.AreEqual(0, calls);
    }

    [Test]
    public void Sequence_StopsOnRunning()
    {
        int calls = 0;

        var sequence = new Sequence(
            new BTAction(() => Status.Running),
            new BTAction(() =>
            {
                calls++;
                return Status.Success;
            })
        );

        Assert.AreEqual(Status.Running, sequence.Tick());
        Assert.AreEqual(0, calls);
    }

    [Test]
    public void Sequence_ReturnsSuccessWhenAllChildrenSucceed()
    {
        var sequence = new Sequence(
            new Condition(() => true),
            new BTAction(() => Status.Success)
        );

        Assert.AreEqual(Status.Success, sequence.Tick());
    }

    [Test]
    public void Condition_ReevaluatesOnEveryTick()
    {
        bool conditionValue = false;

        var condition = new Condition(() => conditionValue);

        Assert.AreEqual(Status.Failure, condition.Tick());

        conditionValue = true;

        Assert.AreEqual(Status.Success, condition.Tick());
    }

    [Test]
    public void Action_ReturnsDelegateStatus()
    {
        var action = new BTAction(() => Status.Running);

        Assert.AreEqual(Status.Running, action.Tick());
    }

    [Test]
    public void BehaviorTree_PrioritizesAttackOverChaseAndPatrol()
    {
        bool canSeePlayer = false;
        bool inAttackRange = false;

        int attacks = 0;
        int chases = 0;
        int patrols = 0;

        var tree = new Selector(
            // Приоритет 1: атака.
            new Sequence(
                new Condition(() => canSeePlayer),
                new Condition(() => inAttackRange),
                new BTAction(() =>
                {
                    attacks++;
                    return Status.Running;
                })
            ),

            // Приоритет 2: преследование.
            new Sequence(
                new Condition(() => canSeePlayer),
                new BTAction(() =>
                {
                    chases++;
                    return Status.Running;
                })
            ),

            // Приоритет 3: патрулирование.
            new BTAction(() =>
            {
                patrols++;
                return Status.Running;
            })
        );

        // Игрок не обнаружен — патрулирование.
        Assert.AreEqual(Status.Running, tree.Tick());
        Assert.AreEqual(1, patrols);
        Assert.AreEqual(0, chases);
        Assert.AreEqual(0, attacks);

        // Игрок обнаружен — преследование.
        canSeePlayer = true;

        Assert.AreEqual(Status.Running, tree.Tick());
        Assert.AreEqual(1, chases);
        Assert.AreEqual(0, attacks);

        // Игрок вошёл в зону атаки — атака получает приоритет.
        inAttackRange = true;

        Assert.AreEqual(Status.Running, tree.Tick());
        Assert.AreEqual(1, attacks);
    }
}
