using System;using System.Threading;using System.Collections.Generic;using NaTrainer;
class T{static int Main(){
 var c=new TrainerCore{SkipEnable=true};
 var e=c.Connect();Console.WriteLine("connect: "+(e??"ok"));if(e!=null)return 1;
 var s=c.Status();Console.WriteLine("status ok={0} credits={1} day={2} phase={3} elapsed={4} speed={5}",s.Ok,s.Credits,s.Day,s.Phase,s.Elapsed,s.Speed);
 c.Run("setCredits",1000000);
 c.Run("addOre",6,500.0);
 c.Run("setDay",30);
 c.Run("setClock",12,30);   // 12:30 -> (750-420)/60*25 = 137.5
 c.Run("flag","oxygen",true);Thread.Sleep(300);
 c.Run("maxAll",TrainerCore.MaxSkills);
 Console.WriteLine("unlock hammer: "+InspectorClient.Json(c.Run("unlockTools",(object)new[]{"hammer"})));
 Console.WriteLine("tools.list: "+InspectorClient.Json(c.Run("tools.list")));
 Console.WriteLine("tools.set: "+InspectorClient.Json(c.Run("tools.set","hammer",new Dictionary<string,object>{{"power",99.0},{"radius",7.5}})));
 Console.WriteLine("speed: "+InspectorClient.Json(c.Run("speed",3.0)));
 Console.WriteLine("status speed="+c.Status().Speed);
 Console.WriteLine("WAIT");Console.Out.Flush();Console.ReadLine();
 Console.WriteLine("devtools: "+c.OpenDevTools());
 Console.WriteLine("reset one(laser, untouched): "+InspectorClient.Json(c.Run("tools.reset","laser")));
 Console.WriteLine("hammer still edited? "+InspectorClient.Json(c.Run("tools.list")));
 Console.WriteLine("reset one(hammer): "+InspectorClient.Json(c.Run("tools.reset","hammer")));
 c.Run("speed",1.0);
 Console.WriteLine("WAIT2");Console.Out.Flush();Console.ReadLine();
 c.Disconnect();Console.WriteLine("disconnected");return 0;}}
