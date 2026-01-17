import { useState, useEffect, useRef } from 'react';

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
  imageUrl?: string;
  imageUrls?: string[];
  stock?: number;
  attributes?: Record<string, any>;
  features?: string[];
}

interface CatalogData {
  products: Product[];
  totalCount: number;
  page: number;
  pageSize: number;
  sellerName?: string;
  shopKey?: string;
  status?: 'loading' | 'completed' | 'error';
  cartId?: string;
}

/**
 * Hook para obtener datos del catálogo desde ChatGPT
 * ChatGPT inyecta los datos a través de window.openai.initialData
 * o desde el structuredContent del tool result
 */
export function useCatalogData(): {
  data: CatalogData | null;
  loading: boolean;
  error: string | null;
} {
  const [data, setData] = useState<CatalogData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const dataSetRef = useRef(false);

  useEffect(() => {
    const loadData = () => {
      try {
        // Intentar obtener datos desde múltiples fuentes donde ChatGPT puede inyectarlos
        
        // 1. Desde window.openai.initialData (inyectado por ChatGPT en el HTML)
        let initialData;
        try {
          initialData = (window as any).openai?.initialData;
        } catch (error) {
          // Silently fail if initialData is not available
          initialData = null;
        }
        if (initialData) {
          const status = initialData.status || 'completed';
          setData({
            products: initialData.products || [],
            totalCount: initialData.totalCount || 0,
            page: initialData.page || 1,
            pageSize: initialData.pageSize || 20,
            sellerName: initialData.sellerName,
            shopKey: initialData.shopKey,
            status: status,
            cartId: initialData.cartId,
          });
          
          // Validar status para determinar loading y error
          if (status === 'loading') {
            setLoading(true);
            setError(null);
          } else if (status === 'error') {
            setLoading(false);
            setError('Error al cargar los datos del catálogo');
          } else {
            setLoading(false);
            setError(null);
          }
          
          dataSetRef.current = true;
          return;
        }

        // 2. Desde window.openai.structuredContent (del tool result)
        const structuredContent = (window as any).openai?.structuredContent;
        if (structuredContent) {
          const status = structuredContent.status || 'completed';
          setData({
            products: structuredContent.products || [],
            totalCount: structuredContent.totalCount || 0,
            page: structuredContent.page || 1,
            pageSize: structuredContent.pageSize || 20,
            sellerName: structuredContent.sellerName,
            shopKey: structuredContent.shopKey,
            status: status,
            cartId: structuredContent.cartId,
          });
          
          // Validar status para determinar loading y error
          if (status === 'loading') {
            setLoading(true);
            setError(null);
          } else if (status === 'error') {
            setLoading(false);
            setError('Error al cargar los datos del catálogo');
          } else {
            setLoading(false);
            setError(null);
          }
          
          dataSetRef.current = true;
          return;
        }

        // 3. Buscar en el DOM por data attributes (ChatGPT puede inyectar datos aquí)
        const dataElement = document.querySelector('[data-catalog-data]');
        if (dataElement) {
          const dataAttr = dataElement.getAttribute('data-catalog-data');
          if (dataAttr) {
            const parsedData = JSON.parse(dataAttr);
            if (parsedData) {
              const status = parsedData.status || 'completed';
              setData({
                products: parsedData.products || [],
                totalCount: parsedData.totalCount || 0,
                page: parsedData.page || 1,
                pageSize: parsedData.pageSize || 20,
                sellerName: parsedData.sellerName,
                shopKey: parsedData.shopKey,
                status: status,
                cartId: parsedData.cartId,
              });
              
              // Validar status para determinar loading y error
              if (status === 'loading') {
                setLoading(true);
                setError(null);
              } else if (status === 'error') {
                setLoading(false);
                setError('Error al cargar los datos del catálogo');
              } else {
                setLoading(false);
                setError(null);
              }
              
              dataSetRef.current = true;
              return;
            }
          }
        }

        // 4. Si no hay datos disponibles inmediatamente, mantener loading true
        // para mostrar skeleton mientras esperamos que ChatGPT inyecte los datos
        // Solo establecer loading false después de un timeout corto si realmente no hay datos
        const timeoutId = setTimeout(() => {
          if (!dataSetRef.current) {
            setData({
              products: [],
              totalCount: 0,
              page: 1,
              pageSize: 20,
              status: 'completed',
            });
            setLoading(false);
          }
        }, 1000);

        return () => clearTimeout(timeoutId);
      } catch (err) {
        console.error('Error reading catalog data:', err);
        setError('Error al leer los datos del catálogo');
        setLoading(false);
      }
    };

    // Cargar datos inmediatamente
    loadData();

    // También escuchar eventos personalizados por si ChatGPT actualiza los datos después
    const handleDataUpdate = (event: CustomEvent) => {
      if (event.detail) {
        const status = event.detail.status || 'completed';
        setData(event.detail);
        
        // Validar status para determinar loading y error
        if (status === 'loading') {
          setLoading(true);
          setError(null);
        } else if (status === 'error') {
          setLoading(false);
          setError('Error al cargar los datos del catálogo');
        } else {
          setLoading(false);
          setError(null);
        }
        dataSetRef.current = true;
      }
    };

    // Función para verificar cambios en structuredContent
    const checkStructuredContent = () => {
      const structuredContent = (window as any).openai?.structuredContent;
      if (structuredContent && !dataSetRef.current) {
        const status = structuredContent.status || 'completed';
        setData({
          products: structuredContent.products || [],
          totalCount: structuredContent.totalCount || 0,
          page: structuredContent.page || 1,
          pageSize: structuredContent.pageSize || 20,
          sellerName: structuredContent.sellerName,
          shopKey: structuredContent.shopKey,
          status: status,
          cartId: structuredContent.cartId,
        });
        
        if (status === 'loading') {
          setLoading(true);
          setError(null);
        } else if (status === 'error') {
          setLoading(false);
          setError('Error al cargar los datos del catálogo');
        } else {
          setLoading(false);
          setError(null);
        }
        dataSetRef.current = true;
      }
    };

    window.addEventListener('catalog-data-update', handleDataUpdate as EventListener);
    
    // Verificar structuredContent periódicamente por si ChatGPT lo actualiza después
    const intervalId = setInterval(checkStructuredContent, 500);
    
    // Limpiar después de 10 segundos para no hacer polling indefinido
    const timeoutId = setTimeout(() => {
      clearInterval(intervalId);
    }, 10000);

    return () => {
      window.removeEventListener('catalog-data-update', handleDataUpdate as EventListener);
      clearInterval(intervalId);
      clearTimeout(timeoutId);
    };
  }, []);

  return { data, loading, error };
}
