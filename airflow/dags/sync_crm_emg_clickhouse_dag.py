from airflow import DAG
from airflow.operators.python import PythonOperator
from datetime import datetime
import psycopg2
from psycopg2.extras import RealDictCursor
import logging
import requests

logger = logging.getLogger(__name__)

default_args = {
    'owner': 'bionic-pro',
    'start_date': datetime(2024, 12, 1)
}

def extract_crm_customers(**context):
    crm_connection = {
        'host': 'crm_db',
        'port': 5432,
        'database': 'crm_db',
        'user': 'crm_user',
        'password': 'crm_password'
    }
    
    try:
        conn = psycopg2.connect(**crm_connection)
        cursor = conn.cursor(cursor_factory=RealDictCursor)
        
        cursor.execute("SELECT * FROM customers")
        customers = cursor.fetchall()
        
        cursor.close()
        conn.close()
        
        logger.info(f"Извлечено {len(customers)} пользователей из CRM PostgreSQL")
        logger.info(f"Sample: {customers[:1]}")
        context['task_instance'].xcom_push(key='crm_customers', value=customers)
        return
    
    except psycopg2.Error as e:
        logger.error(f"Ошибка при подключении к CRM PostgreSQL: {e}")
        raise

def extract_emg_sensor_data(**context):
    try:
        params = {
            "database": "default",
            "query": "SELECT * FROM emg_sensor_data"
        }
        headers = {
            "X-ClickHouse-User": "default",
            "X-ClickHouse-Format": "JSON"
        }
        
        response = requests.post('http://olap_db:8123', params=params, headers=headers)
        logger.info(f"{response}")
        
        data = response.json()
        emg_data = data.get('data', [])
        
        logger.info(f"Извлечено {len(emg_data)} записей EMG данных из ClickHouse")
        logger.info(f"Sample: {emg_data[:1]}")
        context['task_instance'].xcom_push(key='emg_sensor_data', value=emg_data)
        return
    
    except Exception as e:
        logger.error(f"Ошибка при подключении к ClickHouse: {e}")
        raise

def join_crm_and_emg_data(**context):
    ti = context['task_instance']
    customers = ti.xcom_pull(task_ids='extract_crm_customers', key='crm_customers')
    emg_data = ti.xcom_pull(task_ids='extract_emg_sensor_data', key='emg_sensor_data')
    
    # Индекс EMG данных
    emg_by_user = {}
    for emg_record in emg_data:
        user_id = emg_record.get('user_id')
        if user_id not in emg_by_user:
            emg_by_user[user_id] = []
        emg_by_user[user_id].append(emg_record)
    
    logger.info("2")

    joined_data = []
    for user in customers:
        user_id = user.get('id')
        user_emg_data = emg_by_user.get(user_id, [])
        
        if user_emg_data:
            for emg_record in user_emg_data:
                joined_record = {
                    'user_id': user_id,
                    'name': user.get('name'),
                    'phone': user.get('phone'),
                    'email': user.get('email'),
                    'prosthesis_type': emg_record.get('prosthesis_type'),
                    'muscle_group': emg_record.get('muscle_group'),
                    'signal_frequency': emg_record.get('signal_frequency'),
                    'signal_duration': emg_record.get('signal_duration'),
                    'signal_amplitude': emg_record.get('signal_amplitude'),
                    'signal_time': emg_record.get('signal_time')
                }
                joined_data.append(joined_record)
        else:
            joined_record = {
                'user_id': user_id,
                'name': user.get('name'),
                'phone': user.get('phone'),
                'email': user.get('email'),
                'prosthesis_type': 'NULL',
                'muscle_group': 'NULL',
                'signal_frequency': 'NULL',
                'signal_duration': 'NULL',
                'signal_amplitude': 'NULL',
                'signal_time': 'NULL'
            }
            joined_data.append(joined_record)
    
    logger.info(f"Объединено {len(joined_data)} записей из CRM и EMG данных")
    logger.info(f"Sample: {joined_data[:1]}")
    context['task_instance'].xcom_push(key='joined_data', value=joined_data)
    return

def load_joined_data_to_clickhouse(**context):
    ti = context['task_instance']
    joined_data = ti.xcom_pull(task_ids='join_crm_and_emg_data', key='joined_data')
    
    try:
        rows = []
        for record in joined_data[:100]:
            row = f"""({record.get('user_id')}, '{record.get('name')}', '{record.get('phone')}', '{record.get('email')}',
                '{record.get('prosthesis_type')}', '{record.get('muscle_group')}', {record.get('signal_frequency')},
                {record.get('signal_duration')}, {record.get('signal_amplitude')}, '{record.get('signal_time')}')"""
            rows.append(row)
        
        insert_query = f"""INSERT INTO crm_emg_joined
                        (user_id, name, phone, email, prosthesis_type, muscle_group, signal_frequency, signal_duration, signal_amplitude, signal_time)
                        VALUES {','.join(rows)}"""

        params = { "database": "default", "query": insert_query }
        headers = { "X-ClickHouse-User": "default" }

        logger.info(f"{insert_query}")
        
        response = requests.post('http://olap_db:8123', params=params, headers=headers)
        
        if response.status_code != 200:
            raise Exception(f"Failed to insert data: {response.text}")
        
        logger.info(f"Загружено {len(joined_data)} объединенных записей в ClickHouse")
        return
    
    except Exception as e:
        logger.error(f"Ошибка при загрузке данных в ClickHouse: {e}")
        raise

with DAG('sync_crm_emg_to_clickhouse', default_args=default_args, schedule_interval='@once', catchup=False) as dag:
    
    extract_crm_customers_task = PythonOperator(
        task_id='extract_crm_customers',
        python_callable=extract_crm_customers,
        provide_context=True
    )
    
    extract_emg_data_task = PythonOperator(
        task_id='extract_emg_sensor_data',
        python_callable=extract_emg_sensor_data,
        provide_context=True
    )
    
    join_data_task = PythonOperator(
        task_id='join_crm_and_emg_data',
        python_callable=join_crm_and_emg_data,
        provide_context=True
    )
    
    load_to_clickhouse_task = PythonOperator(
        task_id='load_joined_data_to_clickhouse',
        python_callable=load_joined_data_to_clickhouse,
        provide_context=True
    )
    
    extract_crm_customers_task >> join_data_task
    extract_emg_data_task >> join_data_task
    join_data_task >> load_to_clickhouse_task
    