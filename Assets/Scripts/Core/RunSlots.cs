using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    public sealed class RunSlots
    {
        public const int MaxSlots = 3;

        private readonly RunData[] _slots = new RunData[MaxSlots];

        public bool IsFull
        {
            get
            {
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i] == null) return false;
                }
                return true;
            }
        }

        public int Count
        {
            get
            {
                var c = 0;
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i] != null) c++;
                }
                return c;
            }
        }

        public int FirstFreeSlot()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null) return i;
            }
            return -1;
        }

        public RunData Get(int slot)
        {
            if (slot < 0 || slot >= MaxSlots) return null;
            return _slots[slot];
        }

        public IReadOnlyList<RunData> Runs
        {
            get
            {
                var list = new List<RunData>();
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i] != null) list.Add(_slots[i]);
                }
                return list;
            }
        }

        public RunResult Create(int slot, string name, string classId)
        {
            if (IsFull) return RunResult.Fail(RunError.Full);
            if (slot < 0 || slot >= MaxSlots) return RunResult.Fail(RunError.InvalidSlot);
            if (_slots[slot] != null) return RunResult.Fail(RunError.SlotTaken);

            var error = RunNameValidator.Validate(name, out var trimmed);
            if (error != RunError.None) return RunResult.Fail(error);

            if (!ClassCatalog.Exists(classId)) return RunResult.Fail(RunError.UnknownClass);

            var run = new RunData { SlotIndex = slot, Name = trimmed, ClassId = classId, Version = 1 };
            _slots[slot] = run;
            return RunResult.Ok(run);
        }

        public RunResult Delete(int slot)
        {
            if (slot < 0 || slot >= MaxSlots) return RunResult.Fail(RunError.InvalidSlot);
            if (_slots[slot] == null) return RunResult.Fail(RunError.SlotEmpty);

            var removed = _slots[slot];
            _slots[slot] = null;
            return RunResult.Ok(removed);
        }

        public string ToJson()
        {
            var wrapper = new _RunDataWrapper();
            for (int i = 0; i < MaxSlots; i++)
            {
                if (_slots[i] != null)
                    wrapper.runs.Add(_slots[i]);
            }
            return JsonUtility.ToJson(wrapper);
        }

        public static RunSlots FromJson(string json)
        {
            var slots = new RunSlots();
            if (string.IsNullOrEmpty(json)) return slots;

            try
            {
                var wrapper = JsonUtility.FromJson<_RunDataWrapper>(json);
                if (wrapper == null || wrapper.runs == null) return slots;

                var seen = new HashSet<int>();
                foreach (var run in wrapper.runs)
                {
                    if (run == null) continue;
                    if (run.SlotIndex < 0 || run.SlotIndex >= MaxSlots) continue;
                    if (seen.Contains(run.SlotIndex)) continue;
                    seen.Add(run.SlotIndex);
                    slots._slots[run.SlotIndex] = run;
                }
            }
            catch
            {
                // Invalid JSON — return empty RunSlots
            }

            return slots;
        }

        [Serializable]
        private sealed class _RunDataWrapper
        {
            public List<RunData> runs = new List<RunData>();
        }
    }
}
