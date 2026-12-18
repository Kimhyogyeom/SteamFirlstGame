using System.Collections;
using System.Collections.Generic;
using RecordedRoom.Audio;
using RecordedRoom.Player;
using UnityEngine;

namespace RecordedRoom.Chapter
{
    /// <summary>복도 두꺼비집. 퓨즈 3개를 꽂으면 전기가 들어온다.</summary>
    public class FuseBox : MonoBehaviour, IInteractable
    {
        public string Prompt
        {
            get
            {
                var o = ChapterObjectives.Instance;
                if (!o) return null;
                if (o.PowerOn) return Loc.T("fusebox.done");
                return o.FusesFound >= ChapterObjectives.FusesNeeded
                    ? Loc.T("fusebox.insert")
                    : string.Format(Loc.T("fusebox.missing"), o.FusesFound, ChapterObjectives.FusesNeeded);
            }
        }

        public void Interact()
        {
            var o = ChapterObjectives.Instance;
            if (o && !o.PowerOn && o.FusesFound >= ChapterObjectives.FusesNeeded) o.InsertFuses();
        }
    }
}
