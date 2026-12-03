using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Serialization;

namespace Lab3
{
    public interface IBrand
    {
        string BrandName { get; set; }
        string ModelName { get; set; }
        int Power { get; set; }
        int MaxSpeed { get; set; }
        string TypeName { get; }
    }

    [XmlInclude(typeof(PassengerBrand))]
    [XmlInclude(typeof(TruckBrand))]
    public abstract class BrandBase : IBrand
    {
        public string BrandName { get; set; } = "Новая марка";
        public string ModelName { get; set; } = "Модель";
        public int Power { get; set; } = 100;
        public int MaxSpeed { get; set; } = 200;

        [XmlIgnore]
        public abstract string TypeName { get; }

        public void CopyFrom(IBrand obj)
        {
            BrandName = obj.BrandName;
            ModelName = obj.ModelName;
            Power = obj.Power;
            MaxSpeed = obj.MaxSpeed;
        }
    }

    public class PassengerBrand : BrandBase 
    {
        public const string Name = "Легковой";
        public override string TypeName => Name;
    }
    
    public class TruckBrand : BrandBase 
    { 
        public const string Name = "Грузовой";
        public override string TypeName => Name;
    }

    [XmlRoot("Brands")]
    public class BrandsData 
    {
        [XmlArray("Items")]
        [XmlArrayItem("PassengerBrand", typeof(PassengerBrand))]
        [XmlArrayItem("TruckBrand", typeof(TruckBrand))]
        public List<BrandBase> Items { get; set; } = new List<BrandBase>();
    }

    public class Car 
    { 
        public string RegNumber { get; set; } 
    }

    public class PassengerCar : Car
    {
        public string MediaName { get; set; }
        public int Airbags { get; set; }
    }
    public class TruckCar: Car
    {
        public int Wheels { get; set; }
        public double BodyVolume { get; set; }
    }
}
