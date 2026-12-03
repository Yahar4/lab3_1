using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Text;


namespace Lab3
{
    public static class Loader
    {
        private static Dictionary<BrandBase, List<Car>> cache = new Dictionary<BrandBase, List<Car>>();
        private static Random rnd = new Random();
        private static volatile int progress;

        public static event Action<Car> CarGenerated;
        private static object sync = new object();
        
        public static int getProgress()
        {
            return progress;
        }

        public static List<Car> load(BrandBase brand)
        {
            lock(sync)
            {
                if (cache.TryGetValue(brand, out var exists))
                {
                    progress = 100;
                    return exists;
                }
            }
            
            progress = 0;   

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

            lock (sync)
            {
                cache[brand] = list;
            }

            return list;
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
                cache.Remove(brand);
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
