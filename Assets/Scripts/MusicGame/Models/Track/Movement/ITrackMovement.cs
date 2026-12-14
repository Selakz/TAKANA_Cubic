#nullable enable

using System.Collections.Generic;
using System.Linq;
using T3Framework.Runtime;
using T3Framework.Static.Movement;

namespace MusicGame.Models.Track.Movement
{
	public interface ITrackMovement : IChartSerializable
	{
		IMovement<float> Movement1 { get; set; }

		IMovement<float> Movement2 { get; set; }

		float GetPos(T3Time time);

		float GetWidth(T3Time time);

		float GetLeftPos(T3Time time) => GetPos(time) - GetWidth(time) / 2;

		float GetRightPos(T3Time time) => GetPos(time) + GetWidth(time) / 2;

		IEnumerable<T3Time> GetKeyTimes(T3Time start, T3Time end)
			=> Movement1.GetKeyTimes(start, end).Concat(Movement2.GetKeyTimes(start, end));

		public void Nudge(T3Time distance);

		public void Shift(float offset);

		public void Insert(T3Time time, float position, float width);
	}
}