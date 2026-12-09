using System.Net;
using System.Net.Sockets;
using System.Reflection.Metadata;
using System.Text;

class Program 
{
    static Dictionary<string, HashSet<string>> peers = new Dictionary<string, HashSet<string>>();
    static object sync = new object();

    static void Main()
    {
        var listener = new TcpListener(IPAddress.Any, 5000);
        listener.Start();
        Console.WriteLine("Tracker is running on port :5000");

        while (true)
        {
            TcpClient client = listener.AcceptTcpClient();
            Task.Run(() => Handle(client));
        }
    }

    static void Handle(TcpClient client)
    {
        using (client)
        {
            var stream = client.GetStream();
            var writer = new StreamWriter(stream, Encoding.UTF8);
            var reader = new StreamReader(stream, Encoding.UTF8);

            string ip = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();

            string line = reader.ReadLine();
            if (line is null)
            {
                return;
            }

            string[] p = line.Split("\t");
            string reply = "OK";

            lock (sync)
            {
                switch (p[0]) 
                {
                    case "ANNOUNCE":
                        if (!peers.ContainsKey(p[2]))
                        {
                            peers[p[2]] = new HashSet<string>();
                        }
                        peers[p[2]].Add(ip + ":" + p[1]);
                        Console.WriteLine($"{ip}:{p[1]} has {p[2]}");
                        break;

                    case "GET":
                        string me = ip + ":" + p[1];
                        
                        var exists = peers.ContainsKey(p[2]);
                        if (exists)
                        {
                            reply = string.Join(";", peers[p[2]].Where(x => x != me));
                        } else
                        {
                            reply = "";
                        }
                        
                        Console.WriteLine($"? {me} asks {p[2]} -> {reply}");
                        break;

                    case "BYE":
                        Remove(ip + ":" + p[2]);
                        break;

                    case "DEAD":
                        Remove(p[1]);
                        break;
                }
            }
        }

        static void Remove(string endpoint)
        {
            foreach (var set in peers.Values)
            {
                set.Remove(endpoint);
            }
        }
    }
}
