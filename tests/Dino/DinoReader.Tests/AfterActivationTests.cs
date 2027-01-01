using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 819: Resumed work runs after the activation, in order, and not for a window that closed meanwhile.</summary>
public class AfterActivationTests
{
	[Fact]
	public void Work_does_not_run_inside_the_post_call()
	{
		var queue = new Queue<Action>();
		var ran = false;

		AfterActivation.Run(queue.Enqueue, () => true, () => ran = true);

		Assert.False(ran);
		Assert.Single(queue);
	}

	[Fact]
	public void Queued_work_runs_in_the_order_it_was_posted()
	{
		var queue = new Queue<Action>();
		var order = new List<string>();

		AfterActivation.Run(queue.Enqueue, () => true, () => order.Add("first"));
		AfterActivation.Run(queue.Enqueue, () => true, () => order.Add("second"));
		while (queue.Count > 0)
		{
			queue.Dequeue()();
		}

		Assert.Equal(["first", "second"], order);
	}

	[Fact]
	public void Work_is_skipped_when_the_window_closed_before_it_ran()
	{
		var queue = new Queue<Action>();
		var open = true;
		var ran = false;

		AfterActivation.Run(queue.Enqueue, () => open, () => ran = true);
		open = false;
		queue.Dequeue()();

		Assert.False(ran);
	}
}
