using Grpc.Net.Client;

namespace RMS.Web.Utility
{
	public class HttpConnect
	{	
		public GrpcChannel Initial()
		{

			var channel = GrpcChannel.ForAddress("http://localhost:5023", new GrpcChannelOptions
			{
				MaxReceiveMessageSize = null,   // This Max size 4mb
				MaxSendMessageSize = null,
			});
			return channel;
		}
	}
}
