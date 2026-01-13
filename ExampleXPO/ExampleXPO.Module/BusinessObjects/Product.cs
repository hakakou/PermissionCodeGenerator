using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl;
using DevExpress.Xpo;
using System.ComponentModel;

namespace ExampleXPO.Module.BusinessObjects
{
    [DefaultClassOptions]
    [DefaultProperty(nameof(Name))]
    public class Product : BaseObject
    {
        public Product(Session session) : base(session) { }

        string name;
        string description;
        decimal price;
        int stockQuantity;
        DateTime createdDate;

        [Size(200)]
        public string Name
        {
            get { return name; }
            set { SetPropertyValue(nameof(Name), ref name, value); }
        }

        [Size(SizeAttribute.Unlimited)]
        public string Description
        {
            get { return description; }
            set { SetPropertyValue(nameof(Description), ref description, value); }
        }

        public decimal Price
        {
            get { return price; }
            set { SetPropertyValue(nameof(Price), ref price, value); }
        }

        public int StockQuantity
        {
            get { return stockQuantity; }
            set { SetPropertyValue(nameof(StockQuantity), ref stockQuantity, value); }
        }

        public DateTime CreatedDate
        {
            get { return createdDate; }
            set { SetPropertyValue(nameof(CreatedDate), ref createdDate, value); }
        }

        protected override void OnSaving()
        {
            base.OnSaving();
            if (Session.IsNewObject(this))
            {
                SetPropertyValueWithSecurityBypass(nameof(CreatedDate), DateTime.Now);
            }
        }
    }
}
