import React, { useState, useMemo, useEffect, useCallback } from 'react';
import { EmptyMessage } from '@openai/apps-sdk-ui/components/EmptyMessage';
import { useWidgetProps } from '../../hooks/useWidgetProps';
import { useWidgetState } from '../../hooks/useWidgetState';
// import { useMaxHeight } from '../../hooks/useMaxHeight';
import { useDisplayMode } from '../../hooks/useDisplayMode';
import { useRequestsCount } from '../../hooks/useRequestsCount';
import { ProductDetailModal } from './ProductDetailModal';
import { DiscountRequestForm } from './DiscountRequestForm';
import { MyRequestsView } from './MyRequestsView';
import { ImageCarousel } from './ImageCarousel';
import { AvailableOptionsWidget } from './AvailableOptionsWidget';

interface Product {
  id: string;
  vtexProductId?: string;
  name: string;
  description: string;
  price: number;
  sku: string;
  category: string;
  brand: string;
  sellerName?: string;
  shopKey?: string;
  imageUrl?: string; // Deprecated: Use imageUrls instead
  imageUrls?: string[];
  stock: number;
  attributes: Record<string, string>;
  features?: string[];
}

interface CatalogWidgetProps extends Record<string, unknown> {
  products?: Product[];
  totalCount?: number;
  page?: number;
  pageSize?: number;
  status?: "loading" | "completed" | "error";
  widgetState?: {
    selectedCategory?: string;
    quantities?: Record<string, number>;
  };
}

interface CatalogWidgetState extends Record<string, unknown> {
  selectedCategory?: string;
  selectedBrand?: string;
  minPrice?: number;
  maxPrice?: number;
}

const createDefaultWidgetState = (): CatalogWidgetState => ({
  selectedCategory: 'All',
  selectedBrand: 'All',
  minPrice: undefined,
  maxPrice: undefined,
});

export const CatalogWidget: React.FC = () => {
  // Layout hooks
  // const maxHeight = useMaxHeight() ?? undefined;
  const displayMode = useDisplayMode();

  // Widget props and state
  const widgetProps = useWidgetProps<CatalogWidgetProps>(() => ({}));
  const [widgetState, setWidgetState] = useWidgetState<CatalogWidgetState>(
    createDefaultWidgetState
  );

  // Get requests count for the badge
  const { count: requestsCount } = useRequestsCount();

  // Resolve products with priority: widgetState > widgetProps.widgetState > widgetProps > default
  const resolvedProducts = useMemo(() => {
    // Extract structuredContent if available
    const structuredContent = widgetProps && 'structuredContent' in widgetProps
      ? (widgetProps as CatalogWidgetProps & { structuredContent?: CatalogWidgetProps }).structuredContent
      : widgetProps;

    const products = structuredContent?.products ?? widgetProps?.products ?? [];
    
    console.log('[CatalogWidget] Resolved products:', {
      productsCount: products.length,
      hasWidgetProps: !!widgetProps,
      hasStructuredContent: !!(widgetProps && 'structuredContent' in widgetProps),
      widgetPropsKeys: widgetProps ? Object.keys(widgetProps) : [],
      firstProduct: products[0] ? { id: products[0].id, name: products[0].name } : null
    });

    return products;
  }, [widgetProps]);

  // Resolve status from structuredContent or widgetProps
  const resolvedStatus = useMemo(() => {
    const structuredContent = widgetProps && 'structuredContent' in widgetProps
      ? (widgetProps as CatalogWidgetProps & { structuredContent?: CatalogWidgetProps }).structuredContent
      : widgetProps;

    return structuredContent?.status ?? widgetProps?.status ?? "loading";
  }, [widgetProps]);

  // Update loading state based on status
  useEffect(() => {
    // Only stop loading when status is "completed" AND we have widgetProps (meaning data has arrived)
    // If status is "completed" but no products, it means the response was empty (no products match filters)
    if (resolvedStatus === "completed" && widgetProps && Object.keys(widgetProps).length > 0) {
      setIsLoading(false);
    } else if (resolvedStatus === "loading") {
      setIsLoading(true);
    }
    // If status is undefined or not set, keep current loading state
  }, [resolvedStatus, widgetProps]);


  // Resolve selected category with priority
  const resolvedSelectedCategory = useMemo(() => {
    return widgetState?.selectedCategory ??
           widgetProps?.widgetState?.selectedCategory ??
           'All';
  }, [widgetState?.selectedCategory, widgetProps?.widgetState?.selectedCategory]);

  // Local state that syncs with resolved values
  const [selectedCategory, setSelectedCategory] = useState<string>(resolvedSelectedCategory);
  const [selectedBrand, setSelectedBrand] = useState<string>('All');
  const [minPrice, setMinPrice] = useState<number | undefined>(undefined);
  const [maxPrice, setMaxPrice] = useState<number | undefined>(undefined);
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);
  const [activeDiscountProductId, setActiveDiscountProductId] = useState<string | null>(null);
  const [view, setView] = useState<'catalog' | 'requests'>('catalog');
  const [isLoading, setIsLoading] = useState(true);
  
  // Sync local state with resolved values
  useEffect(() => {
    setSelectedCategory((prev) => prev === resolvedSelectedCategory ? prev : resolvedSelectedCategory);
  }, [resolvedSelectedCategory]);

  // Get categories: first from initialData, then from products
  const categories = useMemo(() => {
    // Try to get from window.openai.initialData first
    try {
      const initialData = (window as any).openai?.initialData;
      if (initialData?.categories && Array.isArray(initialData.categories) && initialData.categories.length > 0) {
        return ['All', ...initialData.categories];
      }
    } catch (error) {
      // Silently fail if initialData is not available
    }
    // Fallback to extracting from products
    return ['All', ...Array.from(new Set(resolvedProducts.map(p => p.category)))];
  }, [resolvedProducts]);

  // Get brands: first from initialData, then from products
  const brands = useMemo(() => {
    // Try to get from window.openai.initialData first
    try {
      const initialData = (window as any).openai?.initialData;
      if (initialData?.brands && Array.isArray(initialData.brands) && initialData.brands.length > 0) {
        return ['All', ...initialData.brands];
      }
    } catch (error) {
      // Silently fail if initialData is not available
    }
    // Fallback to extracting from products
    return ['All', ...Array.from(new Set(resolvedProducts.map(p => p.brand).filter(b => b && b.trim() !== '')))];
  }, [resolvedProducts]);

  // Calculate price range from products
  const priceBounds = useMemo(() => {
    if (resolvedProducts.length === 0) return [0, 1000];
    const prices = resolvedProducts.map(p => p.price);
    const min = Math.floor(Math.min(...prices));
    const max = Math.ceil(Math.max(...prices));
    return [min, max];
  }, [resolvedProducts]);

  // Initialize price range if not set
  useEffect(() => {
    if (minPrice === undefined && maxPrice === undefined) {
      // Always initialize, even if bounds are the same (will show single value slider)
      const initialMin = priceBounds[0];
      const initialMax = priceBounds[1] > priceBounds[0] ? priceBounds[1] : priceBounds[0] + 1;
      setMinPrice(initialMin);
      setMaxPrice(initialMax);
    }
  }, [priceBounds]);

  // Filter products by selected filters
  const filteredProducts = useMemo(() => {
    let filtered = resolvedProducts;

    // Filter by category
    if (selectedCategory !== 'All') {
      filtered = filtered.filter(p => p.category === selectedCategory);
    }

    // Filter by brand
    if (selectedBrand !== 'All') {
      filtered = filtered.filter(p => p.brand === selectedBrand);
    }

    // Filter by price range
    if (minPrice !== undefined) {
      filtered = filtered.filter(p => p.price >= minPrice);
    }
    if (maxPrice !== undefined) {
      filtered = filtered.filter(p => p.price <= maxPrice);
    }

    return filtered;
  }, [resolvedProducts, selectedCategory, selectedBrand, minPrice, maxPrice]);

  // Notify ChatGPT of height changes when discount form opens/closes or view changes
  useEffect(() => {
    if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
      // Use a small delay to ensure DOM has updated
      const timeoutId = setTimeout(() => {
        try {
          (window as any).openai.notifyIntrinsicHeight();
        } catch (error) {
          // Silently fail if method is not available
          console.debug('notifyIntrinsicHeight not available:', error);
        }
      }, 100);
      return () => clearTimeout(timeoutId);
    }
  }, [activeDiscountProductId, view, resolvedProducts.length, filteredProducts.length]);

  // Handle discount request
  const handleDiscountRequest = useCallback(async (product: Product, data: { email: string; name: string; suggestedPrice: number }) => {
    try {
      console.log('[handleDiscountRequest] Starting request with:', {
        productId: product.id,
        productIdType: typeof product.id,
        productName: product.name,
        productVtexId: product.vtexProductId,
        data,
        resolvedProductsCount: resolvedProducts.length,
      });

      // Get sessionId from multiple sources (similar to cartId pattern)
      const widgetSessionId = (window as any).openai?.widgetState?.widgetSessionId || 
                             (window as any).openai?.toolOutput?.structuredContent?.sessionId ||
                             (window as any).openai?.toolOutput?.cartId || 
                             (window as any).openai?.structuredContent?.sessionId ||
                             '';

      console.log('[handleDiscountRequest] SessionId:', widgetSessionId);

      // Get the first image URL
      const productImage = product.imageUrls && product.imageUrls.length > 0
        ? product.imageUrls[0]
        : product.imageUrl || '';

      // Use MCP tool callTool instead of direct HTTP fetch
      // This ensures the request goes through ChatGPT's MCP server, not directly to our API
      if (typeof window !== 'undefined' && (window as any).openai?.callTool) {
        try {
          const toolParams = {
            productId: product.id,
            vtexProductId: product.vtexProductId || '',
            productName: product.name,
            productImage: productImage,
            productPrice: product.price,
            userEmail: data.email,
            userName: data.name,
            sessionId: widgetSessionId || undefined, // Send undefined if empty to let backend generate one
            suggestedPrice: data.suggestedPrice,
          };

          console.log('[handleDiscountRequest] Calling MCP tool create_request with params:', {
            ...toolParams,
            productIdType: typeof toolParams.productId,
            productPriceType: typeof toolParams.productPrice,
            suggestedPriceType: typeof toolParams.suggestedPrice,
          });

          const toolResult = await (window as any).openai.callTool('create_request', toolParams);

          console.log('[handleDiscountRequest] Tool result:', {
            toolResult,
            metadata: toolResult?.metadata,
            structuredContent: toolResult?.structuredContent,
            sessionId: toolResult?.metadata?.['openai/widgetSessionId'] || toolResult?.structuredContent?.sessionId
          });

          // Update widgetState with sessionId from tool result metadata
          const resultSessionId = toolResult?.metadata?.['openai/widgetSessionId'] || 
                                 toolResult?.structuredContent?.sessionId ||
                                 widgetSessionId;
          
          if (resultSessionId && typeof window !== 'undefined' && (window as any).openai?.setWidgetState) {
            try {
              await (window as any).openai.setWidgetState({
                widgetSessionId: resultSessionId
              });
            } catch (error) {
              console.debug('setWidgetState not available:', error);
            }
          }

          // Notify height change after successful tool call
          if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
            try {
              (window as any).openai.notifyIntrinsicHeight();
            } catch (error) {
              console.debug('notifyIntrinsicHeight not available:', error);
            }
          }
        } catch (toolError) {
          console.error('Error calling create_request tool:', toolError);
          throw new Error('Error al crear la solicitud mediante MCP tool');
        }
      } else {
        // Fallback to HTTP if callTool is not available (for local development/testing)
        // Note: This will fail in ChatGPT environment as routes resolve to OpenAI's domain
        const response = await fetch('/api/requests', {
          method: 'POST',
          headers: {
            'Content-Type': 'application/json',
          },
          body: JSON.stringify({
            productId: product.id,
            vtexProductId: product.vtexProductId || '',
            productName: product.name,
            productImage: productImage,
            productPrice: product.price,
            userEmail: data.email,
            userName: data.name,
            sessionId: widgetSessionId || undefined,
            suggestedPrice: data.suggestedPrice,
          }),
        });

        if (!response.ok) {
          throw new Error('Error al crear la solicitud');
        }

        await response.json();
        // Update widgetState if we have a sessionId
        if (widgetSessionId && typeof window !== 'undefined' && (window as any).openai?.setWidgetState) {
          try {
            await (window as any).openai.setWidgetState({
              widgetSessionId: widgetSessionId
            });
          } catch (error) {
            console.debug('setWidgetState not available:', error);
          }
        }
      }

      // Close form and notify height change
      setActiveDiscountProductId(null);
      
      // Notify height change immediately and after a delay to ensure proper resizing
      if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
        try {
          (window as any).openai.notifyIntrinsicHeight();
        } catch (error) {
          console.debug('notifyIntrinsicHeight not available:', error);
        }
      }
      
      // Also notify after a delay to ensure the form closing animation completes
      setTimeout(() => {
        if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
          try {
            (window as any).openai.notifyIntrinsicHeight();
          } catch (error) {
            console.debug('notifyIntrinsicHeight not available:', error);
          }
        }
      }, 350); // Wait for animation to complete (300ms + buffer)
    } catch (error) {
      console.error('Error creating discount request:', error);
      throw error;
    }
  }, []);

  const handleCategoryChange = useCallback((category: string) => {
    setSelectedCategory(category);
    setWidgetState(prevState => ({
      ...prevState,
      selectedCategory: category,
    }));
  }, [setWidgetState]);

  const handleBrandChange = useCallback((brand: string) => {
    setSelectedBrand(brand);
    setWidgetState(prevState => ({
      ...prevState,
      selectedBrand: brand,
    }));
  }, [setWidgetState]);

  const handleMinPriceChange = useCallback((value: number) => {
    if (maxPrice === undefined || priceBounds[1] === undefined) return;
    const newMinPrice = Math.min(Math.max(value, priceBounds[0]), maxPrice);
    setMinPrice(newMinPrice);
    setWidgetState(prevState => ({
      ...prevState,
      minPrice: newMinPrice,
    }));
  }, [maxPrice, priceBounds, setWidgetState]);

  const handleMaxPriceChange = useCallback((value: number) => {
    if (minPrice === undefined || priceBounds[1] === undefined) return;
    const newMaxPrice = Math.max(Math.min(value, priceBounds[1]), minPrice);
    setMaxPrice(newMaxPrice);
    setWidgetState(prevState => ({
      ...prevState,
      maxPrice: newMaxPrice,
    }));
  }, [minPrice, priceBounds, setWidgetState]);

  const handleProductClick = useCallback((product: Product) => {
    setSelectedProduct(product);
  }, []);

  const handleCloseModal = useCallback(() => {
    setSelectedProduct(null);
  }, []);

  const handleRequestDiscount = useCallback((product: Product) => {
    setActiveDiscountProductId(product.id);
    // Notificar cambio de altura a ChatGPT
    setTimeout(() => {
      if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
        try {
          (window as any).openai.notifyIntrinsicHeight();
        } catch (error) {
          // Silently fail if method is not available
          console.debug('notifyIntrinsicHeight not available:', error);
        }
      }
    }, 100);
  }, []);

  const handleCloseDiscountForm = useCallback(() => {
    setActiveDiscountProductId(null);
    // Notificar cambio de altura a ChatGPT
    setTimeout(() => {
      if (typeof window !== 'undefined' && (window as any).openai?.notifyIntrinsicHeight) {
        try {
          (window as any).openai.notifyIntrinsicHeight();
        } catch (error) {
          // Silently fail if method is not available
          console.debug('notifyIntrinsicHeight not available:', error);
        }
      }
    }, 100);
  }, []);

  const goToRequests = useCallback(() => {
    setView('requests');
    // Resetear scroll y notificar altura
    if (typeof window !== 'undefined') {
      window.scrollTo({ top: 0 });
      setTimeout(() => {
        if ((window as any).openai?.notifyIntrinsicHeight) {
          try {
            (window as any).openai.notifyIntrinsicHeight();
          } catch (error) {
            console.debug('notifyIntrinsicHeight not available:', error);
          }
        }
      }, 100);
    }
  }, []);

  const goToCatalog = useCallback(() => {
    setView('catalog');
    // Resetear scroll y notificar altura
    if (typeof window !== 'undefined') {
      window.scrollTo({ top: 0 });
      setTimeout(() => {
        if ((window as any).openai?.notifyIntrinsicHeight) {
          try {
            (window as any).openai.notifyIntrinsicHeight();
          } catch (error) {
            console.debug('notifyIntrinsicHeight not available:', error);
          }
        }
      }, 100);
    }
  }, []);

  return (
    <>
      <div 
        className="w-full bg-white flex flex-col"
        style={{
          // maxHeight: maxHeight ? `${maxHeight}px` : 'none',
        }}
      >
      {/* Header */}
      <div className="flex items-center justify-between px-5 py-3.5 bg-white border-b border-black/10">
        <div className="flex items-center gap-2">
          <h1 className="text-lg font-bold text-black">Catálogo</h1>
          {filteredProducts.length > 0 && (
            <span className="text-sm text-black/50">
              ({filteredProducts.length} {filteredProducts.length === 1 ? 'producto' : 'productos'})
            </span>
          )}
        </div>
        {view === 'catalog' && (
          <button
            onClick={goToRequests}
            className="flex items-center gap-2 px-4 py-2 rounded-lg bg-black/[0.06] text-black/80 hover:bg-black/[0.10] transition-all shadow-sm hover:shadow relative"
          >
            <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
            </svg>
            <span className="text-sm font-semibold">Mis Solicitudes</span>
            {requestsCount > 0 && (
              <span className="absolute -top-1 -right-1 flex items-center justify-center min-w-[20px] h-5 px-1.5 rounded-full bg-black text-white text-xs font-bold">
                {requestsCount}
              </span>
            )}
          </button>
        )}
      </div>

      {/* Render view based on state */}
      {view === 'catalog' && (
        <>
      {/* Filters */}
      <div className="px-5 py-4 bg-gradient-to-b from-white to-black/[0.02] border-b border-black/10">
        <div className="flex flex-wrap gap-4 items-start">
          {/* Category Select */}
          <div className="flex-1 min-w-[160px]">
            <label className="block text-xs font-bold text-black/80 mb-2 uppercase tracking-wider">
              Categoría
            </label>
            <select
              value={selectedCategory}
              onChange={(e) => handleCategoryChange(e.target.value)}
              className="w-full px-4 py-2.5 text-sm font-medium border-2 border-black/15 rounded-lg bg-white text-black shadow-sm hover:border-black/30 focus:outline-none focus:ring-2 focus:ring-black/15 focus:border-black/40 transition-all appearance-none cursor-pointer"
              style={{
                backgroundImage: `url("data:image/svg+xml,%3csvg xmlns='http://www.w3.org/2000/svg' fill='none' viewBox='0 0 20 20'%3e%3cpath stroke='%23374151' stroke-linecap='round' stroke-linejoin='round' stroke-width='2' d='M6 8l4 4 4-4'/%3e%3c/svg%3e")`,
                backgroundPosition: 'right 0.75rem center',
                backgroundRepeat: 'no-repeat',
                backgroundSize: '1.25em 1.25em',
                paddingRight: '2.75rem'
              }}
            >
              {categories.map((category) => (
                <option key={category} value={category}>
                  {category}
                </option>
              ))}
            </select>
          </div>

          {/* Brand Select */}
          <div className="flex-1 min-w-[160px]">
            <label className="block text-xs font-bold text-black/80 mb-2 uppercase tracking-wider">
              Marca
            </label>
            <select
              value={selectedBrand}
              onChange={(e) => handleBrandChange(e.target.value)}
              className="w-full px-4 py-2.5 text-sm font-medium border-2 border-black/15 rounded-lg bg-white text-black shadow-sm hover:border-black/30 focus:outline-none focus:ring-2 focus:ring-black/15 focus:border-black/40 transition-all appearance-none cursor-pointer"
              style={{
                backgroundImage: `url("data:image/svg+xml,%3csvg xmlns='http://www.w3.org/2000/svg' fill='none' viewBox='0 0 20 20'%3e%3cpath stroke='%23374151' stroke-linecap='round' stroke-linejoin='round' stroke-width='2' d='M6 8l4 4 4-4'/%3e%3c/svg%3e")`,
                backgroundPosition: 'right 0.75rem center',
                backgroundRepeat: 'no-repeat',
                backgroundSize: '1.25em 1.25em',
                paddingRight: '2.75rem'
              }}
            >
              {brands.map((brand) => (
                <option key={brand} value={brand}>
                  {brand}
                </option>
              ))}
            </select>
          </div>

          {/* Price Range Sliders */}
          {minPrice !== undefined && maxPrice !== undefined && priceBounds[0] !== undefined && priceBounds[1] !== undefined && (
            <div className="flex-1 min-w-[240px]">
              <label className="block text-xs font-bold text-black/80 mb-3 uppercase tracking-wider">
                Rango de Precios
              </label>
              <div className="space-y-5">
                <div>
                  <div className="flex justify-between items-center mb-2.5">
                    <span className="text-xs font-semibold text-black/70">Mínimo</span>
                    <span className="text-base font-bold text-black">${minPrice.toFixed(2)}</span>
                  </div>
                  <input
                    type="range"
                    value={minPrice}
                    min={priceBounds[0]}
                    max={maxPrice > minPrice ? maxPrice : minPrice + 1}
                    step={1}
                    onChange={(e) => handleMinPriceChange(Number(e.target.value))}
                    className="w-full h-2 bg-black/10 rounded-full appearance-none cursor-pointer slider"
                    style={{
                      background: (() => {
                        const range = maxPrice - priceBounds[0];
                        if (range === 0) return 'linear-gradient(to right, #000 0%, #000 100%)';
                        const percentage = ((minPrice - priceBounds[0]) / range) * 100;
                        return `linear-gradient(to right, #000 0%, #000 ${percentage}%, rgba(0,0,0,0.1) ${percentage}%, rgba(0,0,0,0.1) 100%)`;
                      })()
                    }}
                  />
                </div>
                <div>
                  <div className="flex justify-between items-center mb-2.5">
                    <span className="text-xs font-semibold text-black/70">Máximo</span>
                    <span className="text-base font-bold text-black">${maxPrice.toFixed(2)}</span>
                  </div>
                  <input
                    type="range"
                    value={maxPrice}
                    min={minPrice < maxPrice ? minPrice : maxPrice - 1}
                    max={priceBounds[1]}
                    step={1}
                    onChange={(e) => handleMaxPriceChange(Number(e.target.value))}
                    className="w-full h-2 bg-black/10 rounded-full appearance-none cursor-pointer slider"
                    style={{
                      background: (() => {
                        const range = priceBounds[1] - minPrice;
                        if (range === 0) return 'linear-gradient(to right, #000 0%, #000 100%)';
                        const percentage = ((maxPrice - minPrice) / range) * 100;
                        return `linear-gradient(to right, #000 0%, #000 ${percentage}%, rgba(0,0,0,0.1) ${percentage}%, rgba(0,0,0,0.1) 100%)`;
                      })()
                    }}
                  />
                </div>
              </div>
            </div>
          )}
        </div>
      </div>

      {/* Products Grid */}
      <section className="flex-1 overflow-y-auto p-5 bg-gradient-to-b from-white to-black/[0.01]">
        {isLoading || (resolvedStatus === "completed" && resolvedProducts.length === 0 && (!widgetProps || Object.keys(widgetProps).length === 0)) ? (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
            {[...Array(6)].map((_, index) => (
              <div
                key={`skeleton-${index}`}
                className="group relative flex flex-col overflow-hidden rounded-xl border-2 border-black/8 bg-white animate-pulse"
              >
                {/* Skeleton Image */}
                <div className="relative h-64 w-full bg-gray-200"></div>
                
                {/* Skeleton Content */}
                <div className="flex flex-1 flex-col gap-3.5 px-5 pt-4 pb-5">
                  <div className="space-y-1">
                    <div className="flex items-center gap-2 mb-1">
                      <div className="h-5 w-16 bg-gray-200 rounded"></div>
                    </div>
                    <div className="h-6 w-3/4 bg-gray-200 rounded"></div>
                    <div className="h-7 w-24 bg-gray-200 rounded"></div>
                  </div>
                  
                  <div className="h-4 w-full bg-gray-200 rounded"></div>
                  <div className="h-4 w-5/6 bg-gray-200 rounded"></div>
                  
                  {/* Skeleton Quantity and Button */}
                  <div className="flex items-center justify-between gap-3 mt-auto pt-2">
                    <div className="flex items-center rounded-lg bg-gray-200 border border-gray-200 px-2 py-1.5">
                      <div className="h-7 w-7 bg-gray-300 rounded-md"></div>
                      <div className="min-w-[28px] px-2">
                        <div className="h-4 w-4 bg-gray-300 rounded mx-auto"></div>
                      </div>
                      <div className="h-7 w-7 bg-gray-300 rounded-md"></div>
                    </div>
                    <div className="h-8 w-20 bg-gray-200 rounded-lg"></div>
                  </div>
                </div>
              </div>
            ))}
          </div>
        ) : resolvedStatus === "completed" && resolvedProducts.length === 0 ? (
          <div className="py-16 px-4">
            <EmptyMessage>
              <EmptyMessage.Title>No se encontraron productos</EmptyMessage.Title>
              <EmptyMessage.Description>
                Intenta ajustar los filtros para encontrar lo que buscas.
              </EmptyMessage.Description>
            </EmptyMessage>
          </div>
        ) : filteredProducts.length > 0 ? (
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-5">
            {filteredProducts.map((product) => {
              const isOutOfStock = product.stock === 0;

              return (
                <article 
                  key={product.id} 
                  className="group relative flex flex-col overflow-hidden rounded-xl border-2 border-black/8 bg-white transition-all hover:shadow-lg hover:border-black/15"
                >
                  {/* Product Image Carousel */}
                  <div className="relative h-64 w-full overflow-hidden bg-gradient-to-b from-black/[0.02] to-transparent cursor-pointer"
                    onClick={() => handleProductClick(product)}
                  >
                    <ImageCarousel
                      images={
                        product.imageUrls && product.imageUrls.length > 0
                          ? product.imageUrls
                          : product.imageUrl && product.imageUrl.trim() !== ''
                          ? [product.imageUrl]
                          : []
                      }
                      alt={product.name}
                      className="h-64 w-full"
                      showIndicators={true}
                      showNavigation={true}
                      autoPlay={false}
                    />
                    {isOutOfStock && (
                      <div className="absolute top-3 right-3 px-2.5 py-1 bg-red-500 text-white text-xs font-bold rounded-md shadow-md">
                        Agotado
                      </div>
                    )}
                  </div>
                  
                  {/* Product Content */}
                  <div className="flex flex-1 flex-col gap-3.5 px-5 pt-4 pb-5">
                    <div className="space-y-1">
                      <div className="flex items-center gap-2 mb-1">
                        {product.brand && product.brand.trim() !== '' && (
                          <span className="text-xs px-2 py-0.5 rounded bg-gray-100 text-gray-700 font-medium">
                            {product.brand}
                          </span>
                        )}
                      </div>
                      <h3 className="text-lg font-bold text-black leading-tight cursor-pointer"
                        onClick={() => handleProductClick(product)}
                      >
                        {product.name}
                      </h3>
                      <p className="text-xl font-bold text-black">
                        ${product.price.toFixed(2)}
                      </p>
                    </div>
                    
                    <p className="text-sm leading-relaxed text-black/60 line-clamp-2 min-h-[2.5rem]" title={product.description}>
                      {product.description}
                    </p>
                    
                    {/* Request Discount Button */}
                    <div className="mt-auto pt-2">
                      {activeDiscountProductId === product.id ? (
                        <DiscountRequestForm
                          product={product}
                          onClose={handleCloseDiscountForm}
                          onSubmit={(data) => handleDiscountRequest(product, data)}
                        />
                      ) : (
                        <button
                          type="button"
                          onClick={(event) => {
                            event.stopPropagation();
                            handleRequestDiscount(product);
                          }}
                          className="w-full bg-black text-white font-semibold py-2.5 px-4 rounded-lg hover:bg-black/90 transition-colors text-sm shadow-sm hover:shadow-md"
                        >
                          Quiero un descuento
                        </button>
                      )}
                    </div>
                  </div>
                </article>
              );
            })}
          </div>
        ) : (
          <div className="py-16 px-4">
            <EmptyMessage>
              <EmptyMessage.Title>No se encontraron productos</EmptyMessage.Title>
              <EmptyMessage.Description>
                Intenta ajustar los filtros para encontrar lo que buscas.
              </EmptyMessage.Description>
            </EmptyMessage>
          </div>
        )}
      </section>
      
      {/* Available Options - Show at the end when in catalog view */}
      {view === 'catalog' && <AvailableOptionsWidget context="catalog" />}

      {/* Product Detail Modal */}
      {selectedProduct && activeDiscountProductId !== selectedProduct.id && (
        <ProductDetailModal
          product={selectedProduct}
          quantity={0}
          onClose={handleCloseModal}
          onQuantityChange={() => {}}
          onAddToCart={() => {
            handleCloseModal();
            handleRequestDiscount(selectedProduct);
          }}
        />
      )}
        </>
      )}

      {/* My Requests View */}
      {view === 'requests' && (
        <MyRequestsView onBack={goToCatalog} />
      )}
      <style>{`
        input[type="range"].slider::-webkit-slider-thumb {
          appearance: none;
          width: 18px;
          height: 18px;
          border-radius: 50%;
          background: #000;
          cursor: pointer;
          border: 2px solid #fff;
          box-shadow: 0 2px 4px rgba(0,0,0,0.2);
          transition: transform 0.1s ease;
        }
        input[type="range"].slider::-webkit-slider-thumb:hover {
          transform: scale(1.1);
        }
        input[type="range"].slider::-moz-range-thumb {
          width: 18px;
          height: 18px;
          border-radius: 50%;
          background: #000;
          cursor: pointer;
          border: 2px solid #fff;
          box-shadow: 0 2px 4px rgba(0,0,0,0.2);
          transition: transform 0.1s ease;
        }
        input[type="range"].slider::-moz-range-thumb:hover {
          transform: scale(1.1);
        }
        input[type="range"].slider::-ms-thumb {
          width: 18px;
          height: 18px;
          border-radius: 50%;
          background: #000;
          cursor: pointer;
          border: 2px solid #fff;
          box-shadow: 0 2px 4px rgba(0,0,0,0.2);
        }
        select {
          -webkit-appearance: none;
          -moz-appearance: none;
          appearance: none;
        }
      `}</style>
    </div>
    </>
  );
};
