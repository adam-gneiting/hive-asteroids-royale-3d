using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.AI.Algorithms
{
    /// <summary>
    /// Base class for all behavior tree nodes
    /// </summary>
    public abstract class BehaviorNode
    {
        public string name;
        protected List<BehaviorNode> children = new List<BehaviorNode>();

        public BehaviorNode(string nodeName)
        {
            name = nodeName;
        }

        public virtual void AddChild(BehaviorNode child)
        {
            children.Add(child);
        }

        public virtual void RemoveChild(BehaviorNode child)
        {
            children.Remove(child);
        }

        public abstract BehaviorTreeManager.NodeStatus Execute();

        public virtual void Reset() { }
    }

    /// <summary>
    /// Selector node - executes children until one succeeds
    /// </summary>
    public class SelectorNode : BehaviorNode
    {
        private int currentChildIndex = 0;

        public SelectorNode(string name) : base(name) { }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            for (int i = currentChildIndex; i < children.Count; i++)
            {
                var result = children[i].Execute();

                switch (result)
                {
                    case BehaviorTreeManager.NodeStatus.Success:
                        currentChildIndex = 0;
                        return BehaviorTreeManager.NodeStatus.Success;

                    case BehaviorTreeManager.NodeStatus.Running:
                        currentChildIndex = i;
                        return BehaviorTreeManager.NodeStatus.Running;

                    case BehaviorTreeManager.NodeStatus.Failure:
                        continue; // Try next child
                }
            }

            currentChildIndex = 0;
            return BehaviorTreeManager.NodeStatus.Failure;
        }

        public override void Reset()
        {
            currentChildIndex = 0;
            foreach (var child in children)
            {
                child.Reset();
            }
        }
    }

    /// <summary>
    /// Sequence node - executes children in order until one fails
    /// </summary>
    public class SequenceNode : BehaviorNode
    {
        private int currentChildIndex = 0;

        public SequenceNode(string name) : base(name) { }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            for (int i = currentChildIndex; i < children.Count; i++)
            {
                var result = children[i].Execute();

                switch (result)
                {
                    case BehaviorTreeManager.NodeStatus.Failure:
                        currentChildIndex = 0;
                        return BehaviorTreeManager.NodeStatus.Failure;

                    case BehaviorTreeManager.NodeStatus.Running:
                        currentChildIndex = i;
                        return BehaviorTreeManager.NodeStatus.Running;

                    case BehaviorTreeManager.NodeStatus.Success:
                        continue; // Execute next child
                }
            }

            currentChildIndex = 0;
            return BehaviorTreeManager.NodeStatus.Success;
        }

        public override void Reset()
        {
            currentChildIndex = 0;
            foreach (var child in children)
            {
                child.Reset();
            }
        }
    }

    /// <summary>
    /// Parallel node - executes all children simultaneously
    /// </summary>
    public class ParallelNode : BehaviorNode
    {
        public enum ParallelPolicy
        {
            RequireAll,    // All children must succeed
            RequireOne,    // At least one child must succeed
            RequireCount   // Specific number of children must succeed
        }

        private ParallelPolicy policy;
        private int requiredSuccesses;
        private List<BehaviorTreeManager.NodeStatus> childResults;

        public ParallelNode(string name, ParallelPolicy parallelPolicy = ParallelPolicy.RequireAll, int requiredCount = 0) : base(name)
        {
            policy = parallelPolicy;
            requiredSuccesses = requiredCount;
            childResults = new List<BehaviorTreeManager.NodeStatus>();
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            childResults.Clear();
            int successCount = 0;
            int runningCount = 0;

            // Execute all children
            foreach (var child in children)
            {
                var result = child.Execute();
                childResults.Add(result);

                switch (result)
                {
                    case BehaviorTreeManager.NodeStatus.Success:
                        successCount++;
                        break;
                    case BehaviorTreeManager.NodeStatus.Running:
                        runningCount++;
                        break;
                }
            }

            // Evaluate based on policy
            switch (policy)
            {
                case ParallelPolicy.RequireAll:
                    if (successCount == children.Count)
                        return BehaviorTreeManager.NodeStatus.Success;
                    else if (runningCount > 0)
                        return BehaviorTreeManager.NodeStatus.Running;
                    else
                        return BehaviorTreeManager.NodeStatus.Failure;

                case ParallelPolicy.RequireOne:
                    if (successCount > 0)
                        return BehaviorTreeManager.NodeStatus.Success;
                    else if (runningCount > 0)
                        return BehaviorTreeManager.NodeStatus.Running;
                    else
                        return BehaviorTreeManager.NodeStatus.Failure;

                case ParallelPolicy.RequireCount:
                    if (successCount >= requiredSuccesses)
                        return BehaviorTreeManager.NodeStatus.Success;
                    else if (runningCount > 0)
                        return BehaviorTreeManager.NodeStatus.Running;
                    else
                        return BehaviorTreeManager.NodeStatus.Failure;

                default:
                    return BehaviorTreeManager.NodeStatus.Failure;
            }
        }

        public override void Reset()
        {
            childResults.Clear();
            foreach (var child in children)
            {
                child.Reset();
            }
        }
    }

    /// <summary>
    /// Condition node - evaluates a boolean condition
    /// </summary>
    public class ConditionNode : BehaviorNode
    {
        private Func<bool> condition;

        public ConditionNode(string name, Func<bool> conditionFunc) : base(name)
        {
            condition = conditionFunc;
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            try
            {
                return condition.Invoke() ? BehaviorTreeManager.NodeStatus.Success : BehaviorTreeManager.NodeStatus.Failure;
            }
            catch (Exception e)
            {
                Debug.LogError($"Condition node '{name}' threw exception: {e.Message}");
                return BehaviorTreeManager.NodeStatus.Failure;
            }
        }
    }

    /// <summary>
    /// Action node - executes a specific action
    /// </summary>
    public class ActionNode : BehaviorNode
    {
        private Func<BehaviorTreeManager.NodeStatus> action;

        public ActionNode(string name, Func<BehaviorTreeManager.NodeStatus> actionFunc) : base(name)
        {
            action = actionFunc;
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            try
            {
                return action.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"Action node '{name}' threw exception: {e.Message}");
                return BehaviorTreeManager.NodeStatus.Failure;
            }
        }
    }

    /// <summary>
    /// Decorator node - modifies behavior of a single child
    /// </summary>
    public abstract class DecoratorNode : BehaviorNode
    {
        protected BehaviorNode child;

        public DecoratorNode(string name, BehaviorNode childNode) : base(name)
        {
            child = childNode;
        }

        public override void AddChild(BehaviorNode childNode)
        {
            child = childNode;
        }

        public override void RemoveChild(BehaviorNode childNode)
        {
            if (child == childNode)
                child = null;
        }
    }

    /// <summary>
    /// Inverter decorator - inverts the result of its child
    /// </summary>
    public class InverterNode : DecoratorNode
    {
        public InverterNode(string name, BehaviorNode childNode) : base(name, childNode) { }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            if (child == null)
                return BehaviorTreeManager.NodeStatus.Failure;

            var result = child.Execute();

            switch (result)
            {
                case BehaviorTreeManager.NodeStatus.Success:
                    return BehaviorTreeManager.NodeStatus.Failure;
                case BehaviorTreeManager.NodeStatus.Failure:
                    return BehaviorTreeManager.NodeStatus.Success;
                case BehaviorTreeManager.NodeStatus.Running:
                    return BehaviorTreeManager.NodeStatus.Running;
                default:
                    return BehaviorTreeManager.NodeStatus.Failure;
            }
        }
    }

    /// <summary>
    /// Repeater decorator - repeats child node execution
    /// </summary>
    public class RepeaterNode : DecoratorNode
    {
        private int maxRepeats;
        private int currentRepeats;
        private bool infiniteRepeats;

        public RepeaterNode(string name, BehaviorNode childNode, int repeats = -1) : base(name, childNode)
        {
            maxRepeats = repeats;
            infiniteRepeats = repeats < 0;
            currentRepeats = 0;
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            if (child == null)
                return BehaviorTreeManager.NodeStatus.Failure;

            while (infiniteRepeats || currentRepeats < maxRepeats)
            {
                var result = child.Execute();

                if (result == BehaviorTreeManager.NodeStatus.Running)
                    return BehaviorTreeManager.NodeStatus.Running;

                currentRepeats++;
                child.Reset();

                if (!infiniteRepeats && currentRepeats >= maxRepeats)
                    break;
            }

            currentRepeats = 0;
            return BehaviorTreeManager.NodeStatus.Success;
        }

        public override void Reset()
        {
            currentRepeats = 0;
            child?.Reset();
        }
    }

    /// <summary>
    /// Timer decorator - adds timing control to child execution
    /// </summary>
    public class TimerNode : DecoratorNode
    {
        private float duration;
        private float startTime;
        private bool isRunning;

        public TimerNode(string name, BehaviorNode childNode, float timerDuration) : base(name, childNode)
        {
            duration = timerDuration;
            isRunning = false;
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            if (child == null)
                return BehaviorTreeManager.NodeStatus.Failure;

            if (!isRunning)
            {
                startTime = Time.time;
                isRunning = true;
            }

            if (Time.time - startTime >= duration)
            {
                isRunning = false;
                return BehaviorTreeManager.NodeStatus.Success;
            }

            var result = child.Execute();

            if (result != BehaviorTreeManager.NodeStatus.Running)
            {
                isRunning = false;
                return result;
            }

            return BehaviorTreeManager.NodeStatus.Running;
        }

        public override void Reset()
        {
            isRunning = false;
            child?.Reset();
        }
    }

    /// <summary>
    /// Cooldown decorator - prevents child execution until cooldown period expires
    /// </summary>
    public class CooldownNode : DecoratorNode
    {
        private float cooldownTime;
        private float lastExecutionTime;

        public CooldownNode(string name, BehaviorNode childNode, float cooldown) : base(name, childNode)
        {
            cooldownTime = cooldown;
            lastExecutionTime = -cooldownTime; // Allow immediate first execution
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            if (child == null)
                return BehaviorTreeManager.NodeStatus.Failure;

            if (Time.time - lastExecutionTime < cooldownTime)
                return BehaviorTreeManager.NodeStatus.Failure;

            var result = child.Execute();

            if (result != BehaviorTreeManager.NodeStatus.Running)
            {
                lastExecutionTime = Time.time;
            }

            return result;
        }

        public override void Reset()
        {
            child?.Reset();
        }
    }

    /// <summary>
    /// Random selector - randomly selects and executes one child
    /// </summary>
    public class RandomSelectorNode : BehaviorNode
    {
        private System.Random random;

        public RandomSelectorNode(string name) : base(name)
        {
            random = new System.Random();
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            if (children.Count == 0)
                return BehaviorTreeManager.NodeStatus.Failure;

            int randomIndex = random.Next(children.Count);
            return children[randomIndex].Execute();
        }
    }

    /// <summary>
    /// Weighted selector - selects children based on weights
    /// </summary>
    public class WeightedSelectorNode : BehaviorNode
    {
        private List<float> weights;
        private System.Random random;

        public WeightedSelectorNode(string name) : base(name)
        {
            weights = new List<float>();
            random = new System.Random();
        }

        public void AddChild(BehaviorNode child, float weight)
        {
            children.Add(child);
            weights.Add(weight);
        }

        public override BehaviorTreeManager.NodeStatus Execute()
        {
            if (children.Count == 0)
                return BehaviorTreeManager.NodeStatus.Failure;

            float totalWeight = 0f;
            foreach (float weight in weights)
                totalWeight += weight;

            float randomValue = (float)random.NextDouble() * totalWeight;
            float currentWeight = 0f;

            for (int i = 0; i < children.Count; i++)
            {
                currentWeight += weights[i];
                if (randomValue <= currentWeight)
                {
                    return children[i].Execute();
                }
            }

            // Fallback to last child
            return children[children.Count - 1].Execute();
        }
    }
}