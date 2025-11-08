/**
 * Парсит cookie-строку и возвращает объект с данными
 */
export const parseCookies = (): Record<string, string> => {
  const cookies: Record<string, string> = {};
  
  console.log("parseCookies start");

  if (typeof document !== 'undefined') {
    document.cookie.split(';').forEach((cookie) => {

      console.log("parseCookies split " + cookie);

      const [name, value] = cookie.trim().split('=');
      if (name && value) {
        try {
          console.log("parseCookies name " + name);
          console.log("parseCookies value " + value);

          cookies[decodeURIComponent(name)] = decodeURIComponent(value);
        } catch (e) {
          cookies[decodeURIComponent(name)] = value;
        }
      }
    });
  }
  
  return cookies;
};

/**
 * Получить конкретную cookie по имени
 */
export const getCookie = (name: string): string | null => {
  const cookies = parseCookies();
  return cookies[name] || null;
};

/**
 * Проверить наличие session cookie
 */
export const hasSessionCookie = (): boolean => {
  return getCookie('SessionId') !== null;
};

/**
 * Следить за изменениями cookies
 */
export const onCookieChange = (callback: () => void): (() => void) => {
  // Используем Mutation Observer для отслеживания изменений document.cookie
  let previousCookie = document.cookie;
  
  const interval = setInterval(() => {
    if (document.cookie !== previousCookie) {
      previousCookie = document.cookie;
      callback();
    }
  }, 1000);
  
  return () => clearInterval(interval);
};