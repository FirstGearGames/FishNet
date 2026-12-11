using FishNet.CodeGenerating;
using GameKit.Dependencies.Utilities;
using GameKit.Dependencies.Utilities.Types;

namespace FishNet.Object.Prediction
{
    /*
     * These types exist so codegen can declare prediction fields in user assemblies using FishNet types only.
     * When a field is declared directly as a GameKit generic, such as RingBuffer<ReplicateDataContainer<T>>,
     * the user assembly holds a closed generic type from GameKit.Dependencies. Other IL post processors, such as
     * Unity's Jobs post processor, resolve those types using only the user assembly's own references, which do
     * not include GameKit.Dependencies unless the user added it. Resolution then fails and compilation stops. */

    /// <summary>
    /// Queue of received replicates waiting to run.
    /// </summary>
    /// <remarks>This is for internal use only.</remarks>
    [MakePublic]
    internal class ReplicatesQueue<T> : BasicQueue<ReplicateDataContainer<T>> where T : IReplicateData, new() { }

    /// <summary>
    /// History of replicates which have run.
    /// </summary>
    /// <remarks>This is for internal use only.</remarks>
    [MakePublic]
    internal class ReplicatesHistory<T> : RingBuffer<ReplicateDataContainer<T>> where T : IReplicateData, new()
    {
        /// <summary>
        /// Initializes the history with a capacity.
        /// </summary>
        /// <param name = "capacity">Number of entries the history holds.</param>
        public ReplicatesHistory(int capacity) : base(capacity) { }
    }

    /// <summary>
    /// History of reconciles created locally.
    /// </summary>
    /// <remarks>This is for internal use only.</remarks>
    [MakePublic]
    internal class ReconcilesHistory<T> : RingBuffer<LocalReconcile<T>> where T : IReconcileData
    {
        /// <summary>
        /// Initializes the history with a capacity.
        /// </summary>
        /// <param name = "capacity">Number of entries the history holds.</param>
        public ReconcilesHistory(int capacity) : base(capacity) { }
    }
}
