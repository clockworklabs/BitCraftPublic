namespace BitCraft.IconsTool
{
    public readonly struct RenderFilter
    {
        public readonly Layer layer;
        public readonly Icon icon;

        public RenderFilter(Icon icon)
        {
            layer = icon.Layer;
            this.icon = icon;
        }
        public RenderFilter(Layer layer)
        {
            this.layer = layer;
            icon = null;
        }

        public bool Includes(Layer candidate)
        {
            if (layer == null)
            {
                return true;
            }

            for (var ancestor = layer; ancestor != null; ancestor = ancestor.Parent)
            {
                if (ancestor == candidate)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
