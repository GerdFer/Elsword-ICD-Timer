using Epsilon.Alpha.Automata;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Epsilon.Alpha.Elsword.Title
{
    internal class ElswordTitleStateMachine : IStateMachine<ElswordTitleState, ElswordTitleCommand>
    {
        private Dictionary<ElswordTitleStateTransition, ElswordTitleState> _transitions;

        public ElswordTitleStateMachine()
        {
            _transitions = new Dictionary<ElswordTitleStateTransition, ElswordTitleState>()
            {
                { new ElswordTitleStateTransition(ElswordTitleState.None, ElswordTitleCommand.TitleSwap), ElswordTitleState.TitleSwapping },
                { new ElswordTitleStateTransition(ElswordTitleState.NightParade, ElswordTitleCommand.TitleSwap), ElswordTitleState.TitleSwapping },
                { new ElswordTitleStateTransition(ElswordTitleState.TheSettingSun, ElswordTitleCommand.TitleSwap), ElswordTitleState.TitleSwapping },
                { new ElswordTitleStateTransition(ElswordTitleState.TitleSwapping, ElswordTitleCommand.SelectOtherTitle), ElswordTitleState.None },
                { new ElswordTitleStateTransition(ElswordTitleState.TitleSwapping, ElswordTitleCommand.SelectNightParade), ElswordTitleState.NightParade },
                { new ElswordTitleStateTransition(ElswordTitleState.TitleSwapping, ElswordTitleCommand.SelectTheSettingSun), ElswordTitleState.TheSettingSun }
            };

            Reset();
        }

        public void Reset()
        {
            this.CurrentState = ElswordTitleState.None;
            this.CommittedState = ElswordTitleState.None;
            this.PreviousCommittedState = ElswordTitleState.None;
            this.CommittedTimestamp = 0;
        }

        public ElswordTitleState GetNext(ElswordTitleCommand command)
        {
            ElswordTitleStateTransition st = new ElswordTitleStateTransition(this.CurrentState, command);

            if (_transitions.ContainsKey(st))
                return _transitions[st];

            return this.CurrentState;
        }

        public ElswordTitleState MoveNext(ElswordTitleCommand command)
        {
            return MoveNext(command, Stopwatch.GetTimestamp());
        }

        /// <param name="timestamp">Stopwatch timestamp of the input that caused this command.</param>
        public ElswordTitleState MoveNext(ElswordTitleCommand command, long timestamp)
        {
            ElswordTitleState previous = this.CurrentState;
            ElswordTitleState next = GetNext(command);

            this.CurrentState = next;

            // A title is only committed when a selection finishes a swap.
            if (previous == ElswordTitleState.TitleSwapping && next != ElswordTitleState.TitleSwapping)
            {
                this.PreviousCommittedState = this.CommittedState;
                this.CommittedState = next;
                this.CommittedTimestamp = timestamp;
            }

            return this.CurrentState;
        }

        /// <summary>
        /// True if <paramref name="title"/> was the equipped title at <paramref name="timestamp"/>.
        /// While a swap is in progress the previous title is still equipped, and for
        /// <paramref name="graceMs"/> after a swap completes the title that was just replaced still counts.
        /// This keeps a skill/awakening pressed at the same instant as a swap from being lost.
        /// </summary>
        public bool WasActive(ElswordTitleState title, long timestamp, double graceMs)
        {
            if (this.CommittedState == title)
                return true;

            if (graceMs <= 0 || this.PreviousCommittedState != title)
                return false;

            double elapsedMs = (timestamp - this.CommittedTimestamp) * 1000.0 / Stopwatch.Frequency;
            return elapsedMs >= 0 && elapsedMs <= graceMs;
        }

        /// <summary>Includes the transient <see cref="ElswordTitleState.TitleSwapping"/> state.</summary>
        public ElswordTitleState CurrentState { get; private set; }

        /// <summary>The title that is actually equipped. Unchanged while a swap is in progress.</summary>
        public ElswordTitleState CommittedState { get; private set; }

        public ElswordTitleState PreviousCommittedState { get; private set; }

        public long CommittedTimestamp { get; private set; }
    }
}
