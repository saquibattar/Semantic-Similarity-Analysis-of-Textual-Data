<div align="center">
  
  <!-- Logo Section -->
  <img src="https://upload.wikimedia.org/wikipedia/commons/thumb/f/fa/Microsoft_Azure.svg/120px-Microsoft_Azure.svg.png" alt="Microsoft Azure" width="200" height="200">
  <strong style="font-size: 48px; color: #666; margin: 0 20px;"></strong>
  <img src="https://upload.wikimedia.org/wikipedia/commons/thumb/0/04/ChatGPT_logo.svg/120px-ChatGPT_logo.svg.png" alt="OpenAI" width="200" height="200">
  
  <br>
  
  <br>

  <!-- Title Section -->
  # **ML 24/25-09 Semantic Similarity Analysis of Textual Data**
  
  *Cloud-Native Semantic Analysis Platform powered by Microsoft Azure & OpenAI*

</div>

---

## **Table of Contents**
1. [Introduction](#introduction)
2. [Essential from SE Project](#essential-from-se-project)
3. [Project Architecture](#project-architecture)
4. [Workflow Description](#workflow-description)
5. [Project Implementation](#project-implementation)
6. [Azure Deployment](#azure-deployment)
7. [How to Run the Experiment](#how-to-run-the-experiment)
8. [Execution and Results](#execution-and-results)
9. [Future Aspects and Improvements](#future-aspects-and-improvements)
10. [Conclusion](#conclusion)

---

## **1. Introduction**

This project is the next step in the journey of our semantic analysis framework, moving from a local desktop setup to a **fully cloud-hosted solution** on Microsoft Azure.

At its core, the system compares the **meaning** of different pieces of text, not just the words they use. It does this using **embedding techniques** to represent text as numerical vectors, and then measures their closeness with **cosine similarity**.

We have implemented **microservice robustness** where each component operates independently without affecting others, yet they work cohesively as a unified system. This leverages cloud-based services for **high availability and resilience**.
This approach allows us to uncover deep, context-based relationships between documents, paragraphs, or even single sentences. Whether the text is in a PDF, Word file, or plain text format, the system can process it, calculate similarities, and present the results through **interactive visualizations**.

The upgrade to Azure brings:
- Faster and more efficient processing
- A flexible, containerized architecture  
- Automatic handling of large workloads
- Easy result sharing and monitoring

Ultimately, this project blends **machine learning**, **natural language processing**, and **cloud engineering** to make semantic analysis more powerful, scalable, and user-friendly.

### **Key Features**
- Support for multiple document formats (.docx, .pdf, .txt, .md, .json, .xml, .html, xlxsx)
- OpenAI embedding integration for semantic analysis
- Cosine similarity matrix generation
- Interactive visualization with HTML graphs
- Azure Container Instances for scalable execution
- Queue-triggered processing pipeline

---

## **2. Essential from SE Project**

This semester's cloud implementation builds upon our previous Software Engineering project that operated locally. The core research and methodologies remain consistent while transitioning to a distributed cloud architecture.

### **Previous Project Assets Integrated:**

#### **Research Foundation**
- **[Research Paper](https://github.com/PatelAman09/semantic-analysis/blob/759fb785bc76da857bf204e37b25473d9c8f993b/Semantic_Analysis/Documentation/ML_24-25-09-Semantic_Similarity_Analysis_Of_Textual_Data_triVision_Report.pdf)**: "Semantic Analysis Of Textual Data" - providing theoretical background and methodology
- **[Project File](https://github.com/PatelAman09/semantic-analysis/tree/759fb785bc76da857bf204e37b25473d9c8f993b/Semantic_Analysis)**: Complete .NET console application with proven algorithms
- **[Readme.md](https://github.com/PatelAman09/semantic-analysis/blob/759fb785bc76da857bf204e37b25473d9c8f993b/Semantic_Analysis/Documentation/README.md)**

#### **Core Components Migrated to Cloud**
- **Document Processing Pipeline**: Text extraction and cleaning algorithms
- **Embedding Generation**: OpenAI integration for semantic vector creation
- **Similarity Calculation**: Cosine similarity matrix computation
- **Visualization**: HTML graph generation for results presentation

#### **Enhanced for Cloud Deployment**
The local project's monolithic structure has been decomposed into:
- **Containerized services** for independent scaling
- **Queue-driven architecture** for asynchronous processing
- **Azure storage integration** for persistent data management
- **Monitoring and logging** for production readiness

---

## **3. Project Architecture**

<div align="center">
  <img src="https://github.com/user-attachments/assets/80c6f015-504c-4d3b-822d-1dd0ec588cc5" alt="Architecture Diagram" width="800">
  <br>
  <em><strong>Figure 1:</strong> Architecture Diagram of Project</em>
</div>

The cloud architecture employs a **microservices approach** with containerized components orchestrated through Azure services.

| Component | Technology | Purpose | Scaling Strategy |
|-----------|------------|---------|------------------|
| **Container Registry** | Azure Container Registry | Store and manage Docker images | High availability, geo-replication |
| **Container Instance** | Azure Container Instances | Execute semantic analysis workloads | Auto-scaling based on queue depth |
| **Storage Account** | Azure Blob Storage | Persist training data and results | Redundant storage with backup |
| **Training Container** | Blob Container | Store input documents for processing | Unlimited capacity, versioned |
| **Result Container** | Blob Container | Store output CSV and HTML files | Fast access, content delivery |
| **Trigger Queue** | Azure Storage Queue | Manage job execution workflow | FIFO processing, retry logic |
| **Table Storage** | Azure Table | Store experiment metadata | NoSQL, indexed queries |

### **Architecture Benefits**
- **Horizontal Scaling**: Container instances can be spawned based on demand
- **Fault Tolerance**: Failed jobs automatically retry with exponential backoff
- **Resource Optimization**: Pay-per-use model reduces operational costs
- **Monitoring**: Built-in Azure monitoring provides real-time insights
- **Security**: Role-based access control and encrypted storage

---

## **4. Workflow Description**

The cloud-based semantic analysis workflow processes documents through Azure containerized services to generate semantic similarity insights.

### **Stage 1: File Upload and Container Setup**

Users can only upload two documents to the Azure Blob Storage **training container** in the `input_rawfiles` folder. The **Azure Container Registry** provides the pre-built Docker image containing the .NET 9.0 semantic analysis application. An **Azure Container Instance** is created from this image with environment variables (OpenAI API key) and storage connections configured. Container logs begin capturing execution details.

### **Stage 2: Queue Processing Initiation**

The containerized application monitors the **Azure Storage Queue** (`trigger-queue`) for job requests. When a message is received, it parses parameters including:
- Input File (Process two files)
- Experiment ID and file names
- Embedding type (word-level or document-level)
- RequestId
  


### **Stage 3: Data Extraction and JSON Conversion**

The container downloads documents from `input_rawfiles` and extracts text content using format-specific processors (PDF, Word, markdown, etc.). The text undergoes cleaning to remove formatting, special characters, and non-textual elements. Two cleaned JSON files are created and uploaded to the `output_json` folder in the training container. Container logs document extraction completion and file statistics.

### **Stage 4: Embedding Generation**

The application retrieves JSON files from `output_json` and processes them based on the specified embedding type:

**Word-Level Approach**: Tokenizes content into segments, sends each to OpenAI API, receives 3072-dimensional vectors.
**Document-Level Approach**: Processes entire documents as single units for comprehensive embedding vectors.

Results are stored as two CSV files (text + embedding columns) in the `embedding_output` folder. Container logs track API requests, token consumption, and processing statistics.

### **Stage 5: Cosine Similarity Calculation**

The similarity engine retrieves CSV files from `embedding_output` and calculates cosine similarity between all text pairs. This involves loading vectors, computing dot products, and generating a complete similarity matrix using parallel processing for optimization.

### **Stage 6: Final Result Generation**

The pipeline produces two output files:
- **CSV Results**: Similarity matrix with numerical relationships
- **HTML Visualization**: Interactive graphs with bar chart and pie chart.

Both files are uploaded to the **result container** after clean separation from processing data.

### **Stage 7: Metadata and Cleanup**

Experiment metadata (parameters, timestamps, metrics) is stored in **Azure Table Storage**. The container performs cleanup operations, updates final status, and terminates gracefully. The Azure Container Registry maintains the image for future executions.

### **Monitoring and Logging**

Throughout execution, **Container Instance logs** capture processing status, resource utilization, API interactions, and file operations. This provides complete observability for performance monitoring, error tracking, and system optimization while maintaining cost efficiency through the pay-per-use model.

---

## **5. Project Implementation**

### **Core Technologies**
- **.NET 9.0**: Primary application framework
- **Docker**: Containerization platform
- **Azure CLI**: Cloud deployment automation
- **OpenAI API**: Embedding generation service
- **Azure SDK**: Cloud service integration

### **Project Structure**
```
MyCloudProject/
├── Dependencies/
├── Properties/
├── .editorconfig
├── appsettings.json
├── Dockerfile
└── Program.cs

MyCloudProject.Common/
├── Dependencies/
├── ExperimentRequest.cs
├── IExperiment.cs
├── IExperimentResult.cs
├── InitHelpers.cs
└── IStorageProvider.cs

MyExperiment/
├── Dependencies/
├── Interfaces/
│   ├── ICosineSimilarity.cs
│   ├── IDataExtraction.cs
│   └── IEmbeddingProcessor.cs
├── AzureStorageProvider.cs
├── CosineSimilarity.cs
├── DataExtraction.cs
├── EmbeddingProcessor.cs
├── ExperimentRequestMessage.cs
├── Experiment.cs
├── ExperimentResults.cs
├── MyConfig.cs
├── Semantic_Analysis.cs
└── SimilarityGraphGenerator.cs
```

### **Key Implementation Details**

#### **Containerization with Docker Compose**

The project utilizes Docker Compose for containerized deployment, providing environment flexibility and scalable architecture:

```yaml
version: '3.4'
services:
  mycloudproject:
    image: ${DOCKER_REGISTRY-}mycloudproject
    build:
      context: .
      dockerfile: MyCloudProject/Dockerfile
    environment:
      - OPENAI_API_KEY=${OPENAI_API_KEY}
      - MYCLOUDPROJECT_ENVIRONMENT=${MYCLOUDPROJECT_ENVIRONMENT}
```

**Containerization Features:**
- **Service Definition**: Single service architecture with `mycloudproject` as the primary container
- **Dynamic Image Registry**: Uses environment variable `${DOCKER_REGISTRY-}` for flexible registry configuration
- **Build Context**: Root directory context ensures all project dependencies are included
- **Dockerfile Location**: Specific path `MyCloudProject/Dockerfile` for organized project structure
- **Environment Configuration**: Secure injection of sensitive data through environment variables
  - `OPENAI_API_KEY`: OpenAI service authentication token
  - `MYCLOUDPROJECT_ENVIRONMENT`: Runtime environment specification (development/production)

**Deployment Benefits:**
- **Environment Isolation**: Container provides consistent runtime across different deployment environments
- **Scalability**: Docker Compose enables easy scaling of container instances
- **Configuration Management**: Environment-specific settings through variable injection
- **Registry Integration**: Seamless integration with Azure Container Registry for image distribution

### **Container Image Build and Push**

The project uses Docker containerization with Azure Container Registry for cloud deployment.

#### **Build and Deploy Commands**

**Step 1: Build Docker Image**
```bash
# Build the application using Docker Compose
docker compose up --build
```

**Step 2: Tag Image for Azure Registry**
```bash
# Tag the local image for Azure Container Registry
docker tag mycloudproject:latest mycloudregistry.azurecr.io/mycloudproject:submission
```

**Step 3: Push to Azure Container Registry**
```bash
# Authenticate with Azure Container Registry
az acr login --name mycloudregistry

# Push the tagged image to registry
docker push mycloudregistry.azurecr.io/mycloudproject:submission
```

**Step 4: Verify Deployment**
```bash
# Verify successful push
az acr repository show-tags --name mycloudregistry --repository mycloudproject --output table
```

#### **Queue Message Processing Architecture**

The application implements a robust queue-driven processing system using Azure Storage Queue for asynchronous job execution:

**Queue Message Format:**
```json
{
  "InputFile": "process_all",
  "ProcessingMode": "WholeDocument",
  "RequestId": "req_whole_doc_001",
  "ExperimentType": "SemanticAnalysis"
}
```

**Message Parameter Specifications:**

| Parameter | Type | Description | Possible Values |
|-----------|------|-------------|-----------------|
| `InputFile` | String | Defines processing scope for input documents | `"process_all"` (batch processing) |
| `ProcessingMode` | String | Determines embedding generation strategy | `"WholeDocument"`, `"WordByWord"` |
| `RequestId` | String | Unique identifier for experiment tracking | Format: `"req_[mode]_[sequence]"` |
| `ExperimentType` | String | Specifies the type of analysis to perform | `"SemanticAnalysis"` |

**Processing Mode Implementation:**

**WholeDocument Mode:**
- **Strategy**: Treats entire document as single processing unit
- **Embedding Generation**: Creates one comprehensive vector per document
- **Use Case**: Document-level similarity comparison
- **Output**: Single embedding vector per document
- **Performance**: Faster processing, lower API calls

**WordByWord Mode:**
- **Strategy**: Segments document into individual words or phrases
- **Embedding Generation**: Creates separate vectors for each text segment
- **Use Case**: Granular similarity analysis between specific terms
- **Output**: Multiple embedding vectors per document
- **Performance**: Detailed analysis, higher API consumption

**Queue Processing Logic:**
```csharp
logger?.LogInformation("Waiting for experiment requests...");
while (tokeSrc.Token.IsCancellationRequested == false)
{
    IExperimentRequest request = null;
    int queueRetryCount = 0;
    
    // Retry queue operations with exponential backoff
    while (request == null && queueRetryCount < maxRetryAttempts && !tokeSrc.Token.IsCancellationRequested)
    {
        try
        {
            request = await storageProvider.ReceiveExperimentRequestAsync(tokeSrc.Token);
            if (request != null) break;
            
            await Task.Delay(500, tokeSrc.Token);
            break;
        }
        catch
        {
            queueRetryCount++;
            int delayMs = Math.Min(retryDelayMs * (int)Math.Pow(2, queueRetryCount - 1), 30000);
            
            if (queueRetryCount < maxRetryAttempts)
            {
                await Task.Delay(delayMs, tokeSrc.Token);
            }
            else
            {
                await Task.Delay(retryDelayMs, tokeSrc.Token);
                queueRetryCount = 0;
            }
        }
    }
    
    if (request != null)
    {
        await ProcessExperimentRequest(request);
    }
}
```

**Error Handling and Reliability:**
- **Exponential Backoff**: Retry delays increase progressively (2^retry_count) up to 30-second maximum
- **Retry Logic**: Configurable maximum retry attempts with counter reset for continuous operation
- **Cancellation Support**: Graceful shutdown via cancellation token monitoring
- **Exception Isolation**: Individual request failures don't terminate the processing loop

**Asynchronous Processing Benefits:**
- **Continuous Operation**: Non-blocking queue polling with configurable retry mechanisms
- **Resource Optimization**: Automatic memory cleanup and garbage collection cycles
- **Fault Tolerance**: Persistent retry logic ensures message processing resilience
- **Monitoring Integration**: Comprehensive logging for request lifecycle and error tracking
- **Scalable Architecture**: Token-based cancellation enables clean container shutdown and scaling

---

## **6. Azure Deployment**

### **Required Azure Resources**


#### **1. Resource Group **
   
<div align="center">
<img width="1270" height="682" alt="Resource Group Creation" src="https://github.com/user-attachments/assets/8b86cd10-ee41-427a-9d4a-7bbd00ba0c86" />

**Figure 2:** Azure Resource Group creation showing the setup for `RG-triVision` resource group with basic configuration settings
</div>

- Resource group name: `RG-triVision`

#### **2. Storage Account Configuration**
   
<div align="center">
<img width="1772" height="650" alt="Storage Account Configuration" src="https://github.com/user-attachments/assets/fcc08389-cf0f-4210-a659-7747399ae7e1" />

**Figure 3:** Storage Account configuration displaying containers for input documents (`trainingcontainer`), output files (`resultcontainer`), message queue (`trigger-queue`), and metadata storage table
</div>

- Containers:
  - `trainingcontainer` (for input documents)
  - `resultcontainer` (for output files)
- Queue: `trigger-queue`
- Table: Storage table for metadata

#### **3. Container Registry Setup**
   
<div align="center">
<img width="1898" height="689" alt="Container Registry Setup" src="https://github.com/user-attachments/assets/0b10d0cd-13e5-4a78-8982-d1fbfe26d176" />

**Figure 4:** Azure Container Registry showing the repository structure with Docker image tags and registry configuration for containerized application deployment
</div>

- Image repository and tags visible

#### **4. Container Instance**
   
<div align="center">
<img width="1911" height="851" alt="Container Instance Configuration" src="https://github.com/user-attachments/assets/39c9b25f-93e8-4dd6-85f7-17df38f02568"/>

**Figure 5:** Container Instance configuration displaying runtime settings, environment variables, resource allocation, and networking configuration for the processing application
</div>

#### **5. Azure Table Storage - Experiment Results**
   
The system stores experiment metadata and results in Azure Table Storage with the following structure:
   
| Column | Sample Value | Description |
|--------|--------------|-------------|
| PartitionKey | SemanticAnalysis | Groups all semantic analysis experiments |
| RowKey | 0058f1b5-764d-414e-aaf5-15ecd... | Unique experiment identifier (GUID) |
| Timestamp | 2025-08-07T23:01:34.032122Z | Azure table system timestamp |
| Accuracy | 1 | Processing success indicator (1 = success) |
| Description | Semantic similarity analysis using... | Brief experiment description |
| Duration | PT9.91445545 | Processing duration in ISO 8601 format |
| DurationSec | 9, 3, 10, 103, 221, etc| Experiment execution duration in seconds |
| EndTimeUtc | 2025-08-07T23:01:33.373589Z | Experiment completion timestamp |
| ExperimentId | cosinesimilarity_calculation.csv | Output file name/identifier |
| Name | SemanticAnalysisExperiment | Experiment type identifier |
| StartTimeUtc | 2025-08-07T23:01:23.459008Z | Experiment start timestamp |
   
**Table Overview:**
- **Execution Times**: Range from seconds (quick processing) to hours (complex analysis)
- **Success Rate**: All experiments showing accuracy value of 1
- **Output Files**: All experiments generate `cosinesimilarity_calculation.csv` results
- **Experiment Type**: Consistent "SemanticAnalysisExperiment" naming
- **Time Tracking**: Multiple time formats - both ISO 8601 duration and precise UTC timestamps
- **Unique Identifiers**: Each experiment has a distinct GUID-based RowKey
- **Consistent Partitioning**: All entries use "SemanticAnalysis" partition for efficient querying

---

## **7. How to Run the Experiment**

### **Important Configuration Notes**

#### **Storage Account Name**
- **Storage account name is**: `sementicanalysis`
- **Resource Group**: `RG-triVision`
- Always use the exact names as they appear in the Azure account

#### **Processing Modes**
- **WholeDocument**: Processes entire documents as single units for semantic analysis
- **WordByWord**: Processes documents at the word level for fine-grained analysis
- Both modes generate CSV and HTML output files with analysis results

### **Queue Message Structure**
The system uses Azure Storage Queue to trigger experiments. Each message contains job parameters in JSON format:

**WholeDocument Processing Mode:**
```json
{
  "InputFile": "process_all",
  "ProcessingMode": "WholeDocument",
  "RequestId": "req_whole_doc_001",
  "ExperimentType": "SemanticAnalysis"
}
```

**WordByWord Processing Mode:**
```json
{
  "InputFile": "process_all",
  "ProcessingMode": "WordByWord",
  "RequestId": "req_word_by_word_001",
  "ExperimentType": "SemanticAnalysis"
}
```

---

## **Step 1: Authentication & Login**

### **Method A: Azure CLI Authentication**

#### **1.1 Login to Azure Account**
```bash
# Interactive login (opens browser)
az login

# Login with specific tenant
az login --tenant <tenant-id>

# Login with service principal (for automation)
az login --service-principal --username <app-id> --password <password> --tenant <tenant-id>

# Verify login
az account show
```

### **Method B: Azure Portal Authentication**
1. Navigate to [Azure Portal](https://portal.azure.com)
2. Sign in with your Azure credentials
3. Navigate to resource group and then to storage account `semanticanalysis`

---

## **Step 2: Upload Input Documents**

### **Method A: Using Azure Portal**

#### **2.1 Portal Upload Steps**
1. **Navigate to Storage Account**:
   - Go to Azure Portal → Storage accounts → `semanticanalysis`
   
2. **Access Container**:
   - Click "Containers" in the left menu
   - Select `trainingcontainer`
   
3. **Upload Files**:
   - Open folder : `input_rawfiles/` 
   - Click "Upload" button
   - Choose both files
   - Click "Upload"
  
### **Method B: Using Azure Storage Explorer**
1. **Download and Install**: [Azure Storage Explorer](https://azure.microsoft.com/en-us/features/storage-explorer/)
2. **Connect to Account**: Sign in with Azure credentials
3. **Navigate**: Expand subscription → Storage Accounts → `semanticanalysis` → Blob Containers → `trainingcontainer`
4. **Upload**: Drag and drop both files in folder `input_rawfiles/` 

### **Method C: Using Azure CLI**
```bash
# Upload single file
az storage blob upload \
    --account-name sementicanalysis \
    --container-name trainingcontainer \
    --name "input_rawfiles/document1.pdf" \
    --file './local/input/folder'
```
---

## **Step 3: Submit Job Request (Queue Processing)**

### **Method A: Azure Portal Queue Management**

#### **3.1 Access Queue through Portal**
1. **Navigate to Storage Account**: Go to `sementicanalysis` storage account
2. **Access Queues**: Click "Queues" in the left navigation menu
3. **Select Queue**: Click on `trigger-queue`

#### **3.2 Add Message via Portal**
1. **Add Message**: Click "Add message" button
2. **Message Content**: Paste JSON payload:
   ```json
   {
       "InputFile": "process_all",
       "ProcessingMode": "WholeDocument",
       "RequestId": "req_portal_001",
       "ExperimentType": "SemanticAnalysis",
   }
   ```
3. **Set TTL**: Configure message time-to-live (default: 7 days)
4. **Submit**: Click "OK" to add message to queue

### **Method B: Azure CLI Queue Commands**

#### **3.1 Verified Working Steps - Complete Authentication & Job Submission**

**Step 1: Verify Azure Login**
```bash
# Check if you're logged in and verify subscription
az account show
```

**Step 2: Verify Storage Account Access**
```bash
# Verify storage account exists and you have access (use your actual account name)
az storage account show --name sementicanalysis
```

**Step 3: Get Storage Account Key**
```bash
# Get storage account key with resource group
STORAGE_KEY=$(az storage account keys list \
    --account-name sementicanalysis \
    --resource-group RG-triVision \
    --query '[0].value' \
    --output tsv)

# Verify the key was retrieved (should show first 10 characters)
echo "Storage Key Retrieved: ${STORAGE_KEY:0:10}..."
```

**Step 4: Test Queue Connection**
```bash
# Test if the trigger queue exists (this will use the STORAGE_KEY variable)
az storage queue exists --name trigger-queue
```

**Note**: The commands above automatically use the `STORAGE_KEY` variable for authentication without needing to set environment variables explicitly.

#### **3.2 Submit Processing Jobs (Verified Working Commands)**

**WholeDocument Processing Job:**
```bash
az storage message put \
    --queue-name trigger-queue \
    --content '{
        "InputFile": "process_all",
        "ProcessingMode": "WholeDocument",
        "RequestId": "req_whole_doc_001",
        "ExperimentType": "SemanticAnalysis",
        "Timestamp": "'$(date -u +%Y-%m-%dT%H:%M:%SZ)'",
        "Priority": "Normal"
    }' \
    --time-to-live 3600
```

**WordByWord Processing Job:**
```bash
az storage message put \
    --queue-name trigger-queue \
    --content '{
        "InputFile": "process_all",
        "ProcessingMode": "WordByWord",
        "RequestId": "req_word_by_word_001",
        "ExperimentType": "SemanticAnalysis",
        "Timestamp": "'$(date -u +%Y-%m-%dT%H:%M:%SZ)'",
        "Priority": "Normal"
    }' \
    --time-to-live 3600
```

---

## **Step 4: Backend Execution Flow**

Once a job is submitted to the queue, the container instance automatically begins processing. The system polls the `trigger-queue` every 30 seconds and processes messages using an exponential backoff retry mechanism for reliability.

**Document Processing**: The container retrieves and processes files from the `trainingcontainer/input_rawfiles/` directory. Then starts the process of extraction of text content and cleaning it for analysis. The processing mode determines how the content is segmented - either as whole documents or individual words.

**Embedding Generation**: Text content is sent to OpenAI's embedding API to generate high-dimensional vector representations. For WholeDocument mode, documents are chunked into manageable segments while preserving context. For WordByWord mode, individual words are processed with their surrounding context windows.

**Similarity Analysis**: The system computes semantic similarity between processed elements using cosine similarity calculations. It generates comprehensive analysis results including similarity matrices, statistical distributions, and identifies patterns in the document relationships.

**Result Generation**: Upon completion, the system creates timestamped output files in the format `output_{yyyyMMdd_HHmmss}_{Guid}` containing both CSV data with similarity scores and HTML visualizations with interactive charts and graphs. These files are automatically uploaded to the `resultcontainer` for download.

---

## **Step 5: Monitoring & Results**

### **5.1 Check Processing Status**
```bash
# Check queue length
az storage queue metadata show \
    --account-name semanticanalysis \
    --name trigger-queue

# List processing results
az storage blob list \
    --account-name semanticanalysis \
    --container-name resultcontainer \
    --output table
```

### **5.2 Download Results**
```bash
# Get storage account key first
az storage account keys list \
    --account-name sementicanalysis \
    --resource-group RG-triVision \
    --query "[0].value" \
    --output tsv

# Download CSV results
az storage blob download \
    --account-name sementicanalysis \
    --container-name resultcontainer \
    --name "cosinesimilarity_calculation.csv" \
    --file ".local/path" \ #your file location 
    --account-key "Your Account Key"

# Download HTML visualization
az storage blob download \
    --account-name sementicanalysis \
    --container-name resultcontainer \
    --name "Semantic_Analysis.html" \
    --file ".local/path" \ #your file location 
    --account-key "Your Account Key"
```

---

## **Error Handling & Troubleshooting**

### **Common Issues**
1. **Authentication Failures**: Verify Azure credentials and permissions
2. **Queue Access Denied**: Check storage account access keys and RBAC roles
3. **File Upload Errors**: Verify container permissions and file size limits
4. **Processing Timeouts**: Check container instance logs and resource allocation

---

## **8. Execution and Results (with Examples)**

The cloud-based semantic similarity analysis system demonstrates robust performance across different processing modes, generating comprehensive analytical insights with interactive visualizations.

### **8.1 Processing Mode Comparison**

The system supports two distinct analysis approaches, each optimized for different use cases, for example:

| Processing Mode | Granularity | Comparison Count | Best Use Case |
|-----------------|-------------|------------------|---------------|
| **WordByWord** | Individual words/phrases | High (e.g., 19575425 pairs) | Fine-grained semantic analysis |
| **WholeDocument** | Complete documents | Low (e.g., 1 pair) | Document-level similarity |

### **8.2 WordByWord Processing Results**

**Example Analysis: Two 20-word documents**
- **Total Comparisons**: 19575425 word pairs
- **Average Similarity**: 0.3454 (34.54% semantic relatedness)
- **Maximum Score**: 0.599 (59.9% - highly similar word pairs)
- **Minimum Score**: 0.080 (8.0% - least related pairs)

<div align="center">
  <img src="https://github.com/user-attachments/assets/7fdb137e-1e97-4aa5-b3ed-189d55f9d90c" alt="WordByWord Semantic Analysis" width="800">
  <br>
  <em><strong>Figure 6:</strong> WordByWord processing visualization showing first 10000 pairwise similarity comparisons of 3505 and 5585 vectors</em>
</div>

**Key Insights from WordByWord Analysis:**
- **Similarity Distribution**: Majority of word pairs fall in the medium similarity range (0.3-0.6)
- **Pattern Recognition**: The bar chart reveals semantic clusters and outlier relationships
- **Granular Analysis**: Enables identification of specific word relationships and contextual meanings
- **Processing Efficiency**: Handles large comparison (19575425 pairs) with consistent performance

### **8.3 WholeDocument Processing Results**

**Example Analysis: Complete document comparison**
- **Total Comparisons**: 1 document pair
- **Similarity Score**: 0.649 (64.9% semantic similarity)
- **Processing Mode**: Comprehensive document-level embedding
- **Result Consistency**: All metrics (average, maximum, minimum) show 0.649

<div align="center">
  <img src="https://github.com/user-attachments/assets/c72b9fcc-24fd-4e8f-8903-743a14c27a29" alt="WholeDocument Semantic Analysis" width="800">
  <br>
  <em><strong>Figure 7:</strong> WholeDocument processing visualization displaying single document pair comparison </em>
</div>

**Key Insights from WholeDocument Analysis:**
- **Holistic Comparison**: Captures overall document meaning and context
- **Medium Similarity Category**: 64.9% score indicates substantial semantic overlap
- **Unified Metrics**: Single comparison provides clear, definitive similarity assessment
- **Context Preservation**: Maintains document-level semantic relationships

### **8.4 Output Generation and Visualization**

The system generates two primary output formats for each experiment:

#### **CSV Results File**
- **Filename**: `cosinesimilarity_calculation.csv`
- **Structure**: Text pairs and similarity scores.
- **Data Format**: Machine-readable for further analysis
- **Export Capability**: Direct integration with data science workflows

#### **HTML Interactive Dashboard**
- **Filename**: `Semantic_Analysis.html`
- **Components**: 
  - Summary statistics with key metrics
  - Interactive bar charts for pairwise comparisons
  - Pie charts showing similarity category distribution
  - Searchable results table with detailed breakdowns
- **Visual Features**: 
  - Color-coded similarity categories (High: >=0.8, Medium: 0.5-0.8, Low: <0.5)
  - Responsive design for desktop viewing
  - Real-time filtering and search functionality

### **8.5 Performance Metrics**

Based on Azure Table Storage execution logs:

| Metric | Value Range | Description |
|--------|-------------|-------------|
| **Processing Time** | 3-29744.3 seconds | Duration varies significantly by document complexity and processing mode |
| **Success Rate** | 100% | All experiments completed with Accuracy = 1 |
| **File Processing** | cosinesimilarity_calculation.csv | Consistent output format for semantic analysis results |
| **Experiment Types** | SemanticAnalysisExperiment | Unified experiment classification across all runs |
| **Storage Pattern** | Systematic naming | Organized file structure with timestamp-based identification |
| **Queue Processing** | Continuous operation | 24/7 processing capability with automatic retry mechanisms |
| **Resource Optimization** | Variable duration | Efficient scaling from 3 seconds (simple) to 26+ minutes (complex) |
<br>
<br>
<div align="center">
  <img src="https://github.com/user-attachments/assets/4daafff0-9e2b-4afa-9871-2804bb2cf616" alt="metricslatest" width="800">
  <br>
  <em><strong>Figure 8:</strong> Azure container instance performance metrics </em>
</div>
<br>
<br>
<div align="center">
  <img src="https://github.com/user-attachments/assets/6df21a03-01df-4033-a490-1e39fca0d8fb" alt="Table Logs" width="800">
  <br>
  <em><strong>Figure 9:</strong> Azure container table logs </em>
</div>
<br>
<br>
<div align="center">
  <img src="https://github.com/user-attachments/assets/3bad9551-4158-4ca8-a463-3614bacb6a1a" alt="Console Log" width="800">
  <br>
  <em><strong>Figure 10:</strong> Azure container logs </em>
</div>

### **8.6 Scalability Demonstration**

The cloud architecture effectively handles varying workload demands:

- **Small Documents** (~20 words): 3-10 second processing time 
- **Large Documents**: Up to 29744.3 seconds with maintained accuracy
- **Concurrent Processing**: Queue-based system supports multiple simultaneous experiments
- **Resource Management**: Container instances scale automatically based on queue depth

### **8.7 Analysis Quality Assessment**

**Semantic Accuracy Indicators:**
- **High Similarity Pairs** (>=0.8): Semantically related words/documents
- **Medium Similarity Pairs** (0.5-0.8): Contextually connected content
- **Low Similarity Pairs** (<0.5: Distinct semantic concepts

**Validation Methods:**
- Cross-reference with human judgment on sample pairs
- Consistency checks across multiple processing runs
- Comparison with baseline similarity measures

---

## **9. Future Aspects and Improvements**

### **9.1 Technical Enhancements**
- **Machine Learning Integration**: Azure ML for custom embedding models and multi-model ensemble approaches
- **Real-Time Processing**: Event-driven architecture with Azure Event Hub for instant document analysis
- **Multi-Language Support**: Expand semantic analysis beyond English with multilingual models
- **Advanced Formats**: Support PowerPoint, Excel, audio transcriptions, and video subtitles

### **9.2 Infrastructure Improvements**
- **Kubernetes Migration**: Transition to AKS for better resource management and scaling
- **Caching Layer**: Redis implementation to reduce API calls and improve response times
- **Security Enhancement**: Zero trust architecture with end-to-end encryption and compliance frameworks
- **GPU Acceleration**: Utilize Azure GPU instances for faster processing

### **9.3 User Experience**
- **Advanced Visualization**: 3D similarity spaces and interactive network graph analysis
- **API Gateway**: RESTful APIs with authentication for third-party integrations
- **Batch Processing**: Bulk document analysis with progress tracking
- **Dynamic Filtering**: Real-time similarity threshold adjustments

### **9.4 Business Features**
- **Cost Optimization**: Intelligent scaling and spot instance utilization
- **Multi-Tenant Architecture**: Support multiple organizations with isolated environments
- **Enterprise Analytics**: Usage dashboards and SLA monitoring with automated alerting

---

## **10. Conclusion**
The implemented semantic analysis system successfully demonstrates the effectiveness of combining OpenAI's embedding technology with Azure's cloud infrastructure to deliver accurate and scalable text similarity analysis. Through comprehensive testing across different processing modes (WordByWord and WholeDocument), the system achieved consistent performance.
The interactive visualization capabilities, including similarity matrices, statistical distributions, and HTML dashboards, provide users with clear insights into semantic relationships within their textual data.

The cloud-based platform establishes a powerful foundation for semantic analysis applications across multiple domains including document management, content analysis, and knowledge discovery systems. With its proven reliability, cost-effective pay-per-use model, and comprehensive monitoring capabilities, the solution is well-positioned to support enterprise deployments and advance research in natural language processing within modern cloud computing environments.


