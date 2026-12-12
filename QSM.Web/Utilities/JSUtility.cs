using Microsoft.JSInterop;
using Serilog;

namespace QSM.Web.Utilities;

public static class JSUtility
{
	extension(IJSRuntime js)
	{
		public ValueTask Alert(string message)
		{
			try
			{
				return js.InvokeVoidAsync("window.alert", message);
			}
			catch (JSDisconnectedException ex)
			{
				Log.Error(ex, "JavaScript client disconnected while showing alert \"{Message}\"", message);
				return ValueTask.CompletedTask;
			}
		}
	}
}