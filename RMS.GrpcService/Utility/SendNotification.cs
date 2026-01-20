using System.Net;
using System.Text;

namespace RMS.GrpcService.Utility
{
	public class SendNotification
	{
		public async Task<bool> HitNotification(string deviceId, string title ,string body)
		{
			string ServerKey = "AAAAkQzPYug:APA91bH0h6TUJ71YRy3yx_OrTchdwVPMajBenmLiCwZ7sLPUPvwale8P15KlL4EJdvZKDtfSZuQfmriUV4WrVX7S3aiAY_u5uBQFKFD42GzguQfzPVHZMFkrvcfkZlG6waFNrvF4oDag";

			using (var client = new HttpClient())
			{

				client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"key={ServerKey}");
				var obj = new
				{
					to = deviceId,
					//to = "dAjaADEBQ_WqgWBo8wjEcg:APA91bH4gL79SR7HInfhqg_W70Cl1fZ1OCyYjanmoJSh-wf6ksxMEmx8JS-Jel0Ztv4_YuMQa2kKsO_9z3ONg-rznPYEXkfY6QRIz73i23Hl-m8y0HqaIW5x5LLEjcXhj7j29Qkqjvw4",
					priority = "High",
					notification = new
					{
						title = title,
						body = body,
						sound = "notification_default",
						android_channel_id = "fcm_default_channel",

					}
				};

				//serialize object data to json
				string json = Newtonsoft.Json.JsonConvert.SerializeObject(obj);
				// create an http string content
				var data = new StringContent(json, Encoding.UTF8, "application/json");
				HttpResponseMessage response = await client.PostAsync("https://fcm.googleapis.com/fcm/send", data);
				if (response.StatusCode == HttpStatusCode.OK)
				{
					return true;
				}
				else
				{

					return false;
				}
			}
		}
	}
}
