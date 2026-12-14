#nullable enable

using System.Collections.Generic;
using System.Linq;
using T3Framework.Runtime;

namespace T3Framework.Static.Movement
{
	public interface IMovement<TPosition>
	{
		public TPosition GetPos(T3Time time);

		public IEnumerable<T3Time> GetKeyTimes(T3Time start, T3Time end) => Enumerable.Empty<T3Time>();

		public void Nudge(T3Time distance);

		public void Shift(TPosition offset);

		public void Insert(T3Time time, TPosition position);
	}
}