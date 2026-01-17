import { useState, useEffect, useCallback } from 'react';

/**
 * Hook to get the count of product requests for the current session
 */
export const useRequestsCount = (): { count: number; loading: boolean } => {
  const [count, setCount] = useState(0);
  const [loading, setLoading] = useState(true);

  // Get sessionId from ChatGPT (similar to cartId pattern)
  const getSessionId = useCallback(() => {
    if (typeof window === 'undefined') return '';
    
    const widgetSessionId = (window as any).openai?.widgetState?.widgetSessionId || 
                           (window as any).openai?.toolOutput?.structuredContent?.sessionId ||
                           (window as any).openai?.structuredContent?.sessionId ||
                           (window as any).openai?.toolOutput?.cartId || 
                           (window as any).openai?.toolOutput?.structuredContent?.cartId ||
                           '';
    return widgetSessionId;
  }, []);

  // Fetch requests count
  useEffect(() => {
    const sessionId = getSessionId();
    if (!sessionId) {
      setLoading(false);
      setCount(0);
      return;
    }

    const fetchCount = async () => {
      try {
        // Use MCP tool callTool instead of direct HTTP fetch
        if (typeof window !== 'undefined' && (window as any).openai?.callTool) {
          const toolResult = await (window as any).openai.callTool('list_requests', {
            sessionId: sessionId || undefined,
          });

          // Extract requests from tool result
          const requestsData = toolResult?.structuredContent?.requests || [];
          const requestsCount = Array.isArray(requestsData) ? requestsData.length : 0;
          setCount(requestsCount);
        } else {
          // Fallback to HTTP if callTool is not available (for local development/testing)
          const response = await fetch(`/api/requests/session/${encodeURIComponent(sessionId)}`);
          if (response.ok) {
            const data = await response.json();
            const requestsCount = Array.isArray(data) ? data.length : 0;
            setCount(requestsCount);
          }
        }
      } catch (error) {
        console.error('[useRequestsCount] Error fetching requests count:', error);
        setCount(0);
      } finally {
        setLoading(false);
      }
    };

    fetchCount();

    // Poll for updates every 5 seconds
    const intervalId = setInterval(fetchCount, 5000);

    return () => clearInterval(intervalId);
  }, [getSessionId]);

  return { count, loading };
};
