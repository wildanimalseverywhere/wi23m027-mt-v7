using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace wi23m027.v7.transformer.dal.Transformer
{
    public class TransformerInputModel
    {
        public List<string> CustomEntities { get; set; }
        public List<TransformerInputItem> Items { get; set; }
        public TransformerInputModel AddUser(string licenceClass, string userId)
        {
            licenceClass = licenceClass.Trim();
            Items.First(f => f.LicenseClass.Label == licenceClass).AddUser(userId);
            return this;
        }

        public TransformerInputModel AddFeature(string licenceClass, TransformerLicenceableItem feature, decimal amount)
        {
            licenceClass = licenceClass.Trim();
            Items.First(f => f.LicenseClass.Label == licenceClass).AddFeature(feature, amount);
            return this;
        }
        public TransformerInputModel AddCosts(string licenceClass, TransformerCostItem cost)
        {
            licenceClass = licenceClass.Trim();
            Items.First(f => f.LicenseClass.Label == licenceClass).AddCosts(cost);
            return this;
        }
        public TransformerInputModel AddEntityAccess(string licenceClass, string entity)
        {
            licenceClass = licenceClass.Trim();
            Items.First(f => f.LicenseClass.Label == licenceClass).AddEntityAccess(entity);
            return this;
        }
        public TransformerInputModel FromFiles(string amountFile, string assignmentFile, string costsFile, string featuresFile, string requirementsFile, string customEntitiesFile)
        {
            var amountContent = File.ReadAllLines(amountFile).Skip(1).Select(f => f.Split(";")).Select(g => new TransformerInputItem()
            {
                AmountAvailable = int.Parse(g[1]),
                LicenseClass = new TransformerLicenceableItem()
                {
                    Label = g[0],
                },
            }).ToList();
            var model = new TransformerInputModel()
            {
                Items = amountContent,
            };
            File.ReadAllLines(assignmentFile).Skip(1).Select(f => f.Split(";")).ToList().ForEach(t => model.AddUser(t[1], t[0]));

            var featureContent = File.ReadAllLines(featuresFile).Skip(1).Select(f => f.Split(";")).Select(g => new
            {
                AffectedLicense = g[0].Trim(),
                FeatureClass = g[1].Trim(),
                Amount = g[2]
            }).ToList();

            foreach (var item in featureContent)
            {
                model.AddFeature(item.AffectedLicense, new TransformerLicenceableItem()
                {
                    Label = item.FeatureClass,
                }, decimal.Parse(item.Amount));
            }

            var costContent = File.ReadAllLines(costsFile).Skip(1).Select(f => f.Split(";")).Select(g => new
            {
                AffectedLicense = g[0].Trim(),
                Unit = g[1].Trim(),
                Price = g[2].Trim(),
            }).ToList();

            foreach (var item in costContent)
            {
                model.AddCosts(item.AffectedLicense, new TransformerCostItem()
                {
                    PricePerUnit = decimal.Parse(item.Price),
                    Unit = int.Parse(item.Unit)
                });
            }

            var requireMentsContent = File.ReadAllLines(requirementsFile).Skip(1).Select(f => f.Split(";")).Select(g => new
            {
                AffectedLicense = g[0].Trim(),
                Entity = g[1].Trim()
            }).ToList();

            foreach (var item in requireMentsContent)
            {
                model.AddEntityAccess(item.AffectedLicense, item.Entity);
            }

            var customEntities = File.ReadAllLines(customEntitiesFile).Skip(1).Select(f => f.Trim()).ToList();

            model.CustomEntities = customEntities;

            return model;
        }
    }
    public class TransformerFeatureMapping
    {
        public TransformerLicenceableItem License { get; set; }
        public decimal Amount { get; set; }
    }
    public class TransformerInputItem
    {
        public List<TransformerFeatureMapping> IncludedFeatures { get; set; }
        public TransformerLicenceableItem LicenseClass { get; set; }
        public int AmountAvailable { get; set; }
        public List<string> AssignedUsers { get; set; }
        public TransformerCostItem Cost { get; set; }
        public List<string> AccessToEntities { get; set; }

        public TransformerInputItem AddEntityAccess(string entity)
        {
            if (AccessToEntities == null)
                AccessToEntities = new List<string>();
            if (AccessToEntities.Contains(entity))
                return this;
            AccessToEntities.Add(entity);
            return this;
        }
        public TransformerInputItem AddCosts(TransformerCostItem feature)
        {
            Cost = feature;
            return this;
        }
        public TransformerInputItem AddFeature(TransformerLicenceableItem feature, decimal value)
        {
            if (IncludedFeatures == null)
                IncludedFeatures = new List<TransformerFeatureMapping>();
            if (IncludedFeatures.Any(f => f.License == feature))
                return this;
            IncludedFeatures.Add(new TransformerFeatureMapping()
            {
                Amount = value,
                License = feature
            });
            return this;
        }
        public TransformerInputItem AddUser(string user)
        {
            if (AssignedUsers == null)
                AssignedUsers = new List<string>();
            if (AssignedUsers.Contains(user) == false)
                AssignedUsers.Add(user);
            return this;
        }
    }
    public class TransformerCostItem
    {
        public decimal PricePerUnit { get; set; }
        public int Unit { get; set; }
    }

    public class TransformerLicenceableItem
    {
        public string Label { get; set; }
    }
}
