import { useEffect, useState } from 'react';
import { servicesApi } from '../services/api';
import type { ServiceRegistration } from '../services/api';
import { signalRService } from '../services/signalr';
import './Services.css';

export default function Services() {
  const [services, setServices] = useState<ServiceRegistration[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    loadServices();

    const handleServiceRegistered = () => {
      loadServices();
    };

    const handleServiceDeregistered = () => {
      loadServices();
    };

    signalRService.on('OnServiceRegistered', handleServiceRegistered);
    signalRService.on('OnServiceDeregistered', handleServiceDeregistered);

    const interval = setInterval(loadServices, 10000);

    return () => {
      signalRService.off('OnServiceRegistered', handleServiceRegistered);
      signalRService.off('OnServiceDeregistered', handleServiceDeregistered);
      clearInterval(interval);
    };
  }, []);

  const loadServices = async () => {
    try {
      const response = await servicesApi.getAll();
      setServices(response.data.services || []);
    } catch (error) {
      console.error('Failed to load services:', error);
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return <div className="loading">Loading services...</div>;
  }

  return (
    <div className="services">
      <h1>Registered Services ({services.length})</h1>

      {services.length === 0 ? (
        <div className="empty-state">No services registered</div>
      ) : (
        <div className="services-list">
          {services.map((service) => (
            <div key={service.serviceId} className="service-card">
              <div className="service-header">
                <h3>{service.serviceName}</h3>
                <span className={`status ${typeof service.status === 'number' 
                  ? ['inactive', 'active', 'busy', 'error'][service.status] || 'inactive'
                  : service.status.toLowerCase()}`}>
                  {typeof service.status === 'number'
                    ? ['Inactive', 'Active', 'Busy', 'Error'][service.status] || 'Inactive'
                    : service.status}
                </span>
              </div>

              <div className="service-info">
                <div className="info-item">
                  <span className="label">Service ID:</span>
                  <span className="value">{service.serviceId}</span>
                </div>
                <div className="info-item">
                  <span className="label">Registered:</span>
                  <span className="value">
                    {new Date(service.registeredAt).toLocaleString()}
                  </span>
                </div>
                {service.lastHeartbeat && (
                  <div className="info-item">
                    <span className="label">Last Heartbeat:</span>
                    <span className="value">
                      {new Date(service.lastHeartbeat).toLocaleString()}
                    </span>
                  </div>
                )}
              </div>

              <div className="functions-section">
                <h4>Functions ({service.functions.length})</h4>
                <div className="functions-list">
                  {service.functions.map((func, index) => (
                    <div key={index} className="function-item">
                      <div className="function-name">{func.name}</div>
                      {func.description && (
                        <div className="function-description">{func.description}</div>
                      )}
                      <div className="function-channel">
                        Output Channel: <code>{func.outputChannel}</code>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
