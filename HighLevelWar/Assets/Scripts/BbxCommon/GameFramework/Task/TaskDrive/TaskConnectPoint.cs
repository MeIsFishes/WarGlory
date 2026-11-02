using System.Collections.Generic;

namespace BbxCommon.Internal
{
    public enum ETaskConnectPointType
    {
        Single,
        Multiple,
    }

    public class TaskConnectPoint
    {
        public ETaskConnectPointType ConnectPointType = ETaskConnectPointType.Multiple;
        public List<TaskBase> Tasks = new();
        internal List<int> TaskRefrenceIds = new();

        public void Reset()
        {
            // A connect point only references nodes owned by the root task graph.
            // The root's owned-instance list is solely responsible for returning
            // those nodes to their pools. Keep this object alive: an empty connection
            // is omitted from serialized fields, so pooled drive nodes cannot rely on
            // deserialization to recreate it on their next allocation.
            Tasks.Clear();
            TaskRefrenceIds.Clear();
        }
    }
}
