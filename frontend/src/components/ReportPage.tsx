import React, { useEffect } from 'react';
import { useAuth } from '../hooks/useAuth';
import { useApi } from '../hooks/useApi';
import './ReportPage.css';

interface Report {
  id: string;
  title: string;
  description: string;
}

const ReportPage: React.FC = () => {
  const { logout } = useAuth();
  const { data: reports, loading, error, get } = useApi<Report[]>();

  // useEffect(() => {
  //   // Загружаем отчеты при монтировании компонента
  //   get('/api/reports');
  // }, [get]);

  const handleLogout = async () => {
    await logout();
    window.location.href = '/login';
  };

  return (
    <div className="report-container">
      <header className="report-header">
        <h1>Отчеты</h1>
        <button onClick={handleLogout} className="logout-button">
          Выход
        </button>
      </header>

      {loading && <div className="loading">Загрузка...</div>}

      {error && <div className="error">{error}</div>}

      {reports && reports.length > 0 ? (
        <div className="reports-grid">
          {reports.map((report) => (
            <div key={report.id} className="report-card">
              <h2>{report.title}</h2>
              <p>{report.description}</p>
            </div>
          ))}
        </div>
      ) : (
        reports && <div className="empty-message">Отчеты не найдены</div>
      )}
    </div>
  );
};

export default ReportPage;