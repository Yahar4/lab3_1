using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Text;


namespace Lab3
{
    public static class Loader
    {
        private static Dictionary<string, List<Car>> cache = new Dictionary<string, List<Car>>();
        public static string LastSource = "";
        private static Random rnd = new Random();
        private static volatile int progress;

        public static event Action<Car> CarGenerated;
        private static object sync = new object();
        
        public static int getProgress()
        {
            return progress;
        }
        public static string MakeKey(BrandBase brand)
        {
            return $"{brand.BrandName.Trim()};{brand.ModelName.Trim()};{brand.TypeName}".ToLowerInvariant();
        }

        public static List<Car> GetCached(string key)
        {
            lock(sync)
            {
                return cache.TryGetValue(key, out var l) ? new List<Car>(l) : null;
            }
        }

        public static List<Car> load(BrandBase brand)
        {
            string key = MakeKey(brand);

            lock(sync)
            {
                if (cache.TryGetValue(key, out var exists))
                {
                    progress = 100;
                    LastSource = "cache";
                    return exists;
                }
            }
            
            progress = 0;   

            var list = DownloadFromPeers(key);
            if (list is null)
            {
                list = Generate(brand);
                LastSource = "generated locally";
            }

            lock (sync)
            {
                cache[key] = list;
            }
            TrackerClient.Announce(key);
            progress = 100;

            return list;
        }

        private static List<Car> Generate(BrandBase brand)
        {
            int count = rnd.Next(10, 21);
            var list = new List<Car>(); 


            for (int i = 0; i < count; i++)
            {
                Car car;
                if (brand is TruckBrand)
                {
                    car = new TruckCar
                    {
                        RegNumber = RandomPlate(),
                        Wheels = 2 * rnd.Next(2, 7),
                        BodyVolume = Math.Round(rnd.NextDouble() * 40 + 5, 1),
                    };
                } else
                {
                    car = new PassengerCar
                    {
                        RegNumber = RandomPlate(),
                        MediaName = "Магнитола" + rnd.Next(1, 10),
                        Airbags = rnd.Next(2, 11),
                    };
                }
                
                list.Add(car);

                CarGenerated?.Invoke(car);

                Thread.Sleep(rnd.Next(0, 501));

                progress = (i + 1) * 100 / count;
            }

            return list;
        }

        private static List<Car> DownloadFromPeers(string key)
        {
            foreach (string endpoint in TrackerClient.GetPeers(key))
            {
                try
                {
                    string[] a = endpoint.Split(";");
                    using (var client = TrackerClient.Connect(a[0], int.Parse(a[1]))) 
                    {
                        var stream = client.GetStream();
                        var writer = new StreamWriter(stream, Encoding.UTF8);
                        var reader = new StreamReader(stream, Encoding.UTF8);

                        writer.WriteLine("GET\t" + key);
                        string first = reader.ReadLine();

                        if (first is null || first == "NONE")
                        {
                            continue;
                        }

                        int n = int.Parse(first);
                        var list = new List<Car>();
                        for (int i = 0; i < n; i++)
                        {
                            Car car = CarText.FromLine(reader.ReadLine());
                            list.Add(car);
                            CarGenerated?.Invoke(car);
                            progress = (i + 1) * 100 / n;
                        }

                        LastSource = "recieved from peer" + endpoint;
                        return list;
                    }
                }
                catch
                {
                    TrackerClient.Dead(endpoint);
                }
            }

            return null;
        }
        
        private static string RandomPlate()
        {
            const string letters = "QWERTYUIOPASDFGHJKLZXCVBNM";
            return $"{letters[rnd.Next(letters.Length)]}{rnd.Next(100, 1000)}" +
                $"{letters[rnd.Next(letters.Length)]}{letters[rnd.Next(letters.Length)]}" +
                $"{rnd.Next(1,200):D2}";
        }

        internal static void Forget(BrandBase brand)
        {
            lock (sync) 
            {
                cache.Remove(MakeKey(brand));
            }
        }

        internal static void ClearAll()
        {
            lock (sync)
            {
                cache.Clear();
            }
        }

    }
}
