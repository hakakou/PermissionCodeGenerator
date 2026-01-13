using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace ExampleEF.Module.BusinessObjects
{
    [DefaultClassOptions]
    [DefaultProperty(nameof(Name))]
    public class Product : BaseObject
    {
        [MaxLength(200)]
        public virtual string Name { get; set; }

        public virtual string Description { get; set; }

        public virtual decimal Price { get; set; }

        public virtual int StockQuantity { get; set; }

        public virtual DateTime CreatedDate { get; set; }

        public override void OnSaving()
        {
            base.OnSaving();
            if (ObjectSpace.IsNewObject(this))
            {
                SetPropertyValueWithSecurityBypass(nameof(CreatedDate), DateTime.Now);
            }
        }
    }
}
