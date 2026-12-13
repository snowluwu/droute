using System;
using System.ComponentModel.Design;

namespace Droute.Ui
{
    public sealed class DrTabPageCollectionEditor : CollectionEditor
    {
        public DrTabPageCollectionEditor(Type collectionType) : base(collectionType) { }

        protected override Type CreateCollectionItemType() => typeof(DrTabPage);
    }
}
