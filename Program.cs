// ------------------------------------------------------------
// CarOrderingSystem.cs
// Task: Custom car ordering system (Abstract Factory + Builder)
// Language: C# (.NET 6+ Console)
// ------------------------------------------------------------
// PATTERNS USED
// 1) Abstract Factory:
//    - ICarBrandFactory defines a family of "brand-specific" creation logic.
//    - BmwFactory and TeslaFactory create brand-specific builders and production specs.
// 2) Builder:
//    - ICarBuilder incrementally configures a Car (engine, color, interior).
//    - Brand-specific builders validate constraints (e.g., Tesla supports only Electric).
//
// HOW TO RUN
// - Create a new console project: dotnet new console -n CarOrderingDemo
// - Replace Program.cs with this file content OR add this file and set Main below.
// - dotnet run
// ------------------------------------------------------------

using System;

namespace CarOrderingDemo
{
    // Supported configuration options (can be extended without changing factories/builders contract)
    public enum EngineType { Gasoline, Diesel, Hybrid, Electric }
    public enum CarColor { Black, White, Red, Blue, Silver }
    public enum InteriorType { Standard, Luxury, Sport }

    // The product that is being built
    public class Car
    {
        public string Brand { get; internal set; } = "";
        public EngineType Engine { get; internal set; }
        public CarColor Color { get; internal set; }
        public InteriorType Interior { get; internal set; }

        // Brand factory can add manufacturing notes/specs here
        public string ProductionSpec { get; internal set; } = "";

        public override string ToString()
        {
            return $"{Brand} | Engine={Engine}, Color={Color}, Interior={Interior}\nSpec: {ProductionSpec}";
        }
    }

    // A DTO that represents what the customer selected in UI/form
    public record CarConfiguration(EngineType Engine, CarColor Color, InteriorType Interior);

    // ------------------------
    // Builder (interface)
    // ------------------------
    public interface ICarBuilder
    {
        // Fluent configuration
        ICarBuilder SetEngine(EngineType engine);
        ICarBuilder SetColor(CarColor color);
        ICarBuilder SetInterior(InteriorType interior);

        // Finalize and return the product
        Car Build();

        // Start over (useful if you re-use builder instance)
        void Reset();
    }

    // A shared base builder for common steps (color/interior), brand-specific builders override validation
    public abstract class CarBuilderBase : ICarBuilder
    {
        protected Car _car = new Car();
        protected readonly ICarBrandFactory _factory;

        protected CarBuilderBase(ICarBrandFactory factory)
        {
            _factory = factory;
            Reset();
        }

        public void Reset()
        {
            _car = new Car
            {
                Brand = _factory.BrandName
            };
        }

        // Brand-specific builders decide which engines are allowed.
        public abstract ICarBuilder SetEngine(EngineType engine);

        public virtual ICarBuilder SetColor(CarColor color)
        {
            _car.Color = color;
            return this;
        }

        public virtual ICarBuilder SetInterior(InteriorType interior)
        {
            _car.Interior = interior;
            return this;
        }

        public virtual Car Build()
        {
            // The Abstract Factory injects brand-specific production characteristics
            _car.ProductionSpec = _factory.BuildProductionSpec(_car);

            // Return current car and reset builder for potential re-use
            Car ready = _car;
            Reset();
            return ready;
        }
    }

    // ------------------------
    // Abstract Factory (interface)
    // ------------------------
    public interface ICarBrandFactory
    {
        string BrandName { get; }
        ICarBuilder CreateBuilder();

        // Encapsulates brand-specific manufacturing specifics
        string BuildProductionSpec(Car car);
    }

    // ------------------------
    // BMW brand implementation
    // ------------------------
    public class BmwFactory : ICarBrandFactory
    {
        public string BrandName => "BMW";

        public ICarBuilder CreateBuilder()
        {
            // Factory selects the correct builder for this brand.
            return new BmwCarBuilder(this);
        }

        public string BuildProductionSpec(Car car)
        {
            // Example of brand-specific manufacturing notes:
            // - BMW may have different paint process, QA stages, and interior packages.
            return $"Plant=Munich; QA=3-stage; Paint=PremiumCoat; Package={car.Interior}; EngineLine={car.Engine}";
        }
    }

    public class BmwCarBuilder : CarBuilderBase
    {
        public BmwCarBuilder(ICarBrandFactory factory) : base(factory) { }

        public override ICarBuilder SetEngine(EngineType engine)
        {
            // Business rule example (can be changed without touching ordering service):
            // Assume this "BMW plant" supports Gasoline/Diesel/Hybrid only for the task.
            if (engine == EngineType.Electric)
                throw new ArgumentException("BMW factory in this demo does not produce Electric engines.");

            _car.Engine = engine;
            return this;
        }
    }

    // ------------------------
    // Tesla brand implementation
    // ------------------------
    public class TeslaFactory : ICarBrandFactory
    {
        public string BrandName => "Tesla";

        public ICarBuilder CreateBuilder()
        {
            return new TeslaCarBuilder(this);
        }

        public string BuildProductionSpec(Car car)
        {
            // Example of brand-specific manufacturing notes:
            return $"Plant=Fremont; BatteryPack=4680; OTA=Enabled; Interior={car.Interior}; Paint={car.Color}";
        }
    }

    public class TeslaCarBuilder : CarBuilderBase
    {
        public TeslaCarBuilder(ICarBrandFactory factory) : base(factory) { }

        public override ICarBuilder SetEngine(EngineType engine)
        {
            // Tesla rule: only electric
            if (engine != EngineType.Electric)
                throw new ArgumentException("Tesla supports only Electric powertrain.");

            _car.Engine = engine;
            return this;
        }

        public override ICarBuilder SetInterior(InteriorType interior)
        {
            // Tesla rule example: no "Sport" interior in this simplified demo
            if (interior == InteriorType.Sport)
                throw new ArgumentException("Tesla demo factory does not offer Sport interior.");

            return base.SetInterior(interior);
        }
    }

    // ------------------------
    // Director / Ordering service
    // ------------------------
    public class CarOrderService
    {
        // Director knows the BUILD STEPS order, but does not know brand details.
        // Brand details are encapsulated by factory + builder.
        public Car PlaceOrder(ICarBrandFactory factory, CarConfiguration config)
        {
            ICarBuilder builder = factory.CreateBuilder();

            // Typical Builder usage: step-by-step configuration
            builder
                .SetEngine(config.Engine)
                .SetColor(config.Color)
                .SetInterior(config.Interior);

            return builder.Build();
        }
    }

    // ------------------------
    // Demo entry point
    // ------------------------
    public static class Program
    {
        public static void Main()
        {
            var orderService = new CarOrderService();

            // Customer 1: BMW with Diesel + Silver + Luxury
            ICarBrandFactory bmw = new BmwFactory();
            var bmwConfig = new CarConfiguration(EngineType.Diesel, CarColor.Silver, InteriorType.Luxury);
            Car bmwCar = orderService.PlaceOrder(bmw, bmwConfig);
            Console.WriteLine("ORDER #1");
            Console.WriteLine(bmwCar);
            Console.WriteLine();

            // Customer 2: Tesla with Electric + Red + Standard
            ICarBrandFactory tesla = new TeslaFactory();
            var teslaConfig = new CarConfiguration(EngineType.Electric, CarColor.Red, InteriorType.Standard);
            Car teslaCar = orderService.PlaceOrder(tesla, teslaConfig);
            Console.WriteLine("ORDER #2");
            Console.WriteLine(teslaCar);
            Console.WriteLine();

            // Customer 3: Invalid order example (Tesla + Diesel)
            try
            {
                var invalidConfig = new CarConfiguration(EngineType.Diesel, CarColor.White, InteriorType.Standard);
                Car invalid = orderService.PlaceOrder(tesla, invalidConfig);
                Console.WriteLine(invalid);
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine("ORDER #3 (expected failure)");
                Console.WriteLine($"Error: {ex.Message}");
            }
        }
    }
}
